//! **The noon storm on seed 2468, offscreen, as a picture** — `cargo run --offline
//! -p voxel-client --example cloud-storm-shot` writes `docs/baselines/cloud-storm.png`.
//!
//! The cloud is the model's own: the same seed, clock, 20 km square and CloudField the
//! `cloud-profile` example measures, drawn by the same `CloudCubes` octree and `WorldPipeline`
//! the game draws with, into an offscreen target. No window opens. The camera is the map's own
//! orthographic kind: a side elevation from the sun's side, so a cloud's width on the picture is
//! its real width. A dashed orange line is drawn over the pixels at the model's own
//! `TROPOPAUSE_M` in the tallest tower core's plane, so the flat ceiling and the storm's top above
//! it can be read in the same picture.
//!
//! The numbers printed with the picture are the checks a picture cannot make by eye: the tower
//! core and anvil columns, how many cloudy columns rise above the tropopause, and the distance
//! from every cloud leaf to the octree's domain faces.

use voxel_appearance::sky::SkyInputs;
use voxel_client::shading::GpuRig;
use voxel_client::{
    offscreen_device_for, skylight, Camera, CloudCubes, CloudField, Scene, WorldPipeline,
    DEPTH_FORMAT,
};
use voxel_shapers::climate::TICKS_PER_DAY;
use voxel_shapers::clouds::{self, CloudGenus, STORM_OVERSHOOT_M, TROPOPAUSE_M};
use voxel_shapers::spec::{Config, WorldSpec};
use voxel_shapers::terrain;

const FORMAT: wgpu::TextureFormat = wgpu::TextureFormat::Bgra8UnormSrgb;
const WIDTH: u32 = 960;
const HEIGHT: u32 = 540;
const SEED: u64 = 2468;
const HIGH_BASE_AGL_M: f64 = 750.0;
const OUT: &str = "docs/baselines/cloud-storm.png";

fn main() {
    let spec = WorldSpec::new(SEED, Config::default());
    let tick = TICKS_PER_DAY / 2;

    // ---- the same storm the profile measures: find its tower cores and anvils ----
    let mut towers: Vec<(f64, f64)> = Vec::new();
    let mut anvils: Vec<(f64, f64)> = Vec::new();
    for i in 0..81 {
        for j in 0..81 {
            let x = i as f64 * 250.0 - 10_000.0;
            let z = j as f64 * 250.0 - 10_000.0;
            let Some(column) = clouds::cloud_column(&spec, x, z, tick) else {
                continue;
            };
            if column.genus != CloudGenus::Cumulonimbus {
                continue;
            }
            let base_agl = column.base_m - terrain::elevation_m(&spec, x, z);
            if base_agl >= HIGH_BASE_AGL_M {
                anvils.push((x, z));
            } else if clouds::is_storm_core(&spec, x, z, tick) {
                towers.push((x, z));
            }
        }
    }
    // The picture frames the tallest tower core the noon storm has.
    let (tx, tz, tower_top) = towers.iter().fold((0.0, 0.0, 0.0), |best, &(x, z)| {
        let top = clouds::cloud_column(&spec, x, z, tick).map_or(0.0, |c| c.top_m);
        if top > best.2 {
            (x, z, top)
        } else {
            best
        }
    });
    println!(
        "storm on seed {SEED} at noon: {} tower core(s), {} anvil column(s) on the 250 m scan; tallest tower core at ({tx}, {tz}), top {tower_top:.0} engine m ({:.1} km real)",
        towers.len(),
        anvils.len(),
        tower_top * 8.0 / 1000.0
    );
    let centre = (tx, tz);

    // ---- the model's own field and octree around that storm ----
    let field = CloudField::sample(&spec, tick, [centre.0, centre.1]);
    let cloudy_columns = field.cloudy;
    let above = field
        .columns
        .iter()
        .filter(|c| c[0] > 0.0 && f64::from(c[2]) > TROPOPAUSE_M + 1.0)
        .count();
    let max_top = field.slab_top_m;
    let (mut anvil_texels, mut anvil_xmin, mut anvil_xmax, mut anvil_zmin, mut anvil_zmax) =
        (0usize, f64::INFINITY, f64::NEG_INFINITY, f64::INFINITY, f64::NEG_INFINITY);
    let (mut anvil_local, mut anvil_local_far) = (0usize, 0.0f64);
    let mut anvil_near_min = f64::INFINITY;
    for j in 0..voxel_client::cloud_field::CLOUD_COLUMNS {
        for i in 0..voxel_client::cloud_field::CLOUD_COLUMNS {
            let Some(texel) = field.texel(i, j) else { continue };
            if texel[0] <= 0.0 {
                continue;
            }
            let [x, z] = field.column_centre_m(i, j);
            let ground = terrain::elevation_m(&spec, x, z);
            if f64::from(texel[1]) - ground >= HIGH_BASE_AGL_M {
                anvil_texels += 1;
                anvil_xmin = anvil_xmin.min(x);
                anvil_xmax = anvil_xmax.max(x);
                anvil_zmin = anvil_zmin.min(z);
                anvil_zmax = anvil_zmax.max(z);
                let r = ((x - centre.0).powi(2) + (z - centre.1).powi(2)).sqrt();
                if r <= 3_750.0 {
                    anvil_local += 1;
                    anvil_local_far = anvil_local_far.max(r);
                }
                if r <= 3_750.0 {
                    anvil_near_min = anvil_near_min.min(r);
                }
            }
        }
    }
    println!(
        "at the field's own 64 m columns: {anvil_texels} anvil column(s) in the field, span {:.0} x {:.0} m; {anvil_local} within the 30 km real radius of the tallest tower core, farthest {:.0} engine m ({:.1} km real); {above} column(s) above the tropopause",
        anvil_xmax - anvil_xmin,
        anvil_zmax - anvil_zmin,
        anvil_local_far,
        anvil_local_far * 8.0 / 1000.0
    );
    println!("nearest anvil column to the tallest tower core: {anvil_near_min:.0} engine m ({:.1} km real) (64 m columns)", anvil_near_min * 8.0 / 1000.0);
    println!(
        "field: {cloudy_columns} cloudy column(s) of {}, top max {:.0} engine m ({:.1} km real), {above} column(s) above the tropopause ({:.0} engine m = {:.1} km real), ceiling {:.0} engine m ({:.1} km real)",
        field.columns.len(),
        max_top,
        max_top * 8.0 / 1000.0,
        TROPOPAUSE_M,
        TROPOPAUSE_M * 8.0 / 1000.0,
        TROPOPAUSE_M + STORM_OVERSHOOT_M,
        (TROPOPAUSE_M + STORM_OVERSHOOT_M) * 8.0 / 1000.0
    );

    let (device, queue, adapter, samples) = offscreen_device_for(FORMAT).expect("a GPU");
    println!("adapter: {adapter}, target format {FORMAT:?}, drawn at {samples}x samples");
    let registry = voxel_shapers::materials::registry().expect("the registry");
    let shading = voxel_shapers::materials::shading_field().expect("the shading field");
    let materials = voxel_client::table(&registry, &shading).expect("every admitted material derives");
    let daylight = skylight::daylight_of(&spec, tick, SkyInputs::default(), 0)
        .expect("an atmosphere at noon");
    let gpu_rig = GpuRig::from_rig(&skylight::exposed(&daylight.rig)).expect("the rig fits");
    let mut world = WorldPipeline::new(&device, &queue, FORMAT, &materials, &gpu_rig, samples)
        .expect("the world pipeline builds");
    let inputs = SkyInputs::default();
    let peak = skylight::peak_sun_luminance(&spec, inputs);
    let air = voxel_client::sun::air_at(&spec, 0.0, 0.0, tick);
    world.write_sky_model(&skylight::SkyModel::of(
        &daylight.sky,
        &air,
        peak,
        &voxel_shapers::sky::moon_position(&spec, tick, 0),
    ));

    // ---- the camera: on the sun's side of the storm, looking slightly up ----
    let sun = voxel_shapers::sky::direction_of(daylight.sun_altitude_deg, daylight.sky.sun_azimuth_deg);
    let sun_len = (sun[0] * sun[0] + sun[2] * sun[2]).sqrt().max(1e-6);
    let dir = [sun[0] / sun_len, sun[2] / sun_len];
    // An orthographic side elevation: a wide-scale reading, like the map camera, so a cloud's
    // width is its real width wherever it stands. Half-height 900 engine m frames base to ceiling
    // and 3,200 engine m of width; the eye looks horizontally from the sun's side.
    let half_height = 900.0;
    let distance = 3_000.0;
    let eye = [
        centre.0 + dir[0] * distance,
        800.0,
        centre.1 + dir[1] * distance,
    ];
    let mut camera = Camera::orthographic(
        eye,
        WIDTH as f64 / HEIGHT as f64,
        half_height,
        (-dir[0]).atan2(-dir[1]),
        0.0,
    );
    let pixel_angle = ((2.0 * half_height / HEIGHT as f64) / 1_500.0) as f32;
    camera.near_m = 0.1;
    let line_y = project(&camera, [tx, TROPOPAUSE_M, tz], WIDTH, HEIGHT).map(|(_, y)| y);
    let top_y = project(&camera, [tx, tower_top, tz], WIDTH, HEIGHT).map(|(_, y)| y);
    println!(
        "camera orthographic, half-height {half_height:.0} engine m ({:.1} km real) on the sun's side; tower top projects to y = {:.1} px, the tropopause line at the tower axis to y = {:.1} px ({:.1} px above the line)",
        half_height * 8.0 / 1000.0,
        top_y.unwrap_or(f64::NAN),
        line_y.unwrap_or(f64::NAN),
        line_y.unwrap_or(f64::NAN) - top_y.unwrap_or(f64::NAN)
    );

    let cubes = CloudCubes::build(&field, eye, pixel_angle as f64);
    let corner = cubes.domain_corner_m;
    let domain_top = corner[1] + voxel_client::cloud_cubes::CLOUD_DOMAIN_M;
    let domain_right = corner[0] + voxel_client::cloud_cubes::CLOUD_DOMAIN_M;
    let domain_far = corner[2] + voxel_client::cloud_cubes::CLOUD_DOMAIN_M;
    println!(
        "octree: {} cells, {} records, {} origins, rung {:.1} m, {} clipped; domain corner {corner:?}; vertical margin {:.0} m, horizontal margins {:.0} / {:.0} m",
        cubes.cells,
        cubes.records.len(),
        cubes.origins.len(),
        cubes.cell_m,
        cubes.clipped,
        domain_top - max_top,
        (field.origin_m[0] - corner[0]).min(domain_right - field.origin_m[0]),
        (field.origin_m[1] - corner[2]).min(domain_far - field.origin_m[1]),
    );

    // ---- the offscreen target, drawn by the game's own world pipeline ----
    let colour = device.create_texture(&wgpu::TextureDescriptor {
        label: Some("cloud-storm-shot colour"),
        size: wgpu::Extent3d {
            width: WIDTH,
            height: HEIGHT,
            depth_or_array_layers: 1,
        },
        mip_level_count: 1,
        sample_count: 1,
        dimension: wgpu::TextureDimension::D2,
        format: FORMAT,
        usage: wgpu::TextureUsages::RENDER_ATTACHMENT | wgpu::TextureUsages::COPY_SRC,
        view_formats: &[],
    });
    let multisampled = (samples > 1).then(|| {
        device.create_texture(&wgpu::TextureDescriptor {
            label: Some("cloud-storm-shot colour msaa"),
            size: wgpu::Extent3d {
                width: WIDTH,
                height: HEIGHT,
                depth_or_array_layers: 1,
            },
            mip_level_count: 1,
            sample_count: samples,
            dimension: wgpu::TextureDimension::D2,
            format: FORMAT,
            usage: wgpu::TextureUsages::RENDER_ATTACHMENT,
            view_formats: &[],
        })
    });
    let depth = device.create_texture(&wgpu::TextureDescriptor {
        label: Some("cloud-storm-shot depth"),
        size: wgpu::Extent3d {
            width: WIDTH,
            height: HEIGHT,
            depth_or_array_layers: 1,
        },
        mip_level_count: 1,
        sample_count: samples,
        dimension: wgpu::TextureDimension::D2,
        format: DEPTH_FORMAT,
        usage: wgpu::TextureUsages::RENDER_ATTACHMENT,
        view_formats: &[],
    });
    let colour_view = colour.create_view(&wgpu::TextureViewDescriptor::default());
    let msaa_view = multisampled
        .as_ref()
        .map(|texture| texture.create_view(&wgpu::TextureViewDescriptor::default()));
    let (target, resolve) = match &msaa_view {
        Some(msaa) => (msaa, Some(&colour_view)),
        None => (&colour_view, None),
    };
    let depth_view = depth.create_view(&wgpu::TextureViewDescriptor::default());
    let bare = Scene::build_with_detail(Vec::<voxel_mesh::Mesh>::new().iter(), eye);
    let scene = bare.clone().with_clouds(&cubes);
    let mut encoder = device.create_command_encoder(&wgpu::CommandEncoderDescriptor {
        label: Some("cloud-storm-shot"),
    });
    world.draw(
        &mut encoder,
        target,
        &depth_view,
        resolve,
        &scene,
        &camera,
        pixel_angle,
    );
    queue.submit(Some(encoder.finish()));
    let mut pixels = read_back(&device, &queue, &colour);

    // ---- a dashes reference line at the model's tropopause, in the storm's own plane ----
    let (right, _, _) = camera.basis();
    let mut marks = 0usize;
    for k in -180i32..=180 {
        let along = k as f64 * 10.0;
        let point = [
            centre.0 + right[0] * along,
            TROPOPAUSE_M,
            centre.1 + right[2] * along,
        ];
        let Some((px, py)) = project(&camera, point, WIDTH, HEIGHT) else {
            continue;
        };
        if (k.rem_euclid(12)) >= 6 {
            continue;
        }
        for dy in 0..2 {
            let x = px.round() as i32;
            let y = py.round() as i32 + dy;
            if x >= 0 && x < WIDTH as i32 && y >= 0 && y < HEIGHT as i32 {
                let at = (y as usize * WIDTH as usize + x as usize) * 4;
                pixels[at] = 255;
                pixels[at + 1] = 150;
                pixels[at + 2] = 30;
                pixels[at + 3] = 255;
                marks += 1;
            }
        }
    }
    println!("tropopause marker: {marks} orange pixel(s) at {TROPOPAUSE_M:.0} engine m ({:.1} km real)", TROPOPAUSE_M * 8.0 / 1000.0);
    write_png(OUT, &pixels);
    println!("wrote {OUT}");

    if std::env::var_os("SHPLOINGUS_CLOUD_FRAME_COST").is_some() {
        measure_frame_cost(
            &spec, &device, &queue, &mut world, &colour, &depth_view, target, resolve, &bare,
            &field, &camera, pixel_angle, eye, centre, tick,
        );
    }
}

/// **What the cloud costs in a frame** — offscreen, no window, same seed and camera.
///
/// Four skies at the picture's own camera: noon storm, noon with the storm columns removed,
/// midnight storm, midnight with the storm columns removed. Every frame is drawn by the game's
/// [`WorldPipeline`] and read back, so the time is the whole frame and not a submission. Three
/// batches of thirty frames are timed after eight warm-up frames, and the median of the three
/// medians is the number. A storm column is one whose top is above the model's tropopause; the
/// no-storm baseline keeps every ordinary cloud column on the same field and camera.
#[allow(clippy::too_many_arguments)]
fn measure_frame_cost(
    spec: &WorldSpec,
    device: &wgpu::Device,
    queue: &wgpu::Queue,
    world: &mut WorldPipeline,
    colour: &wgpu::Texture,
    depth_view: &wgpu::TextureView,
    target: &wgpu::TextureView,
    resolve: Option<&wgpu::TextureView>,
    bare: &Scene,
    field: &CloudField,
    camera: &Camera,
    pixel_angle: f32,
    eye: [f64; 3],
    centre: (f64, f64),
    noon_tick: u64,
) {
    use std::time::Instant;
    const BATCHES: usize = 3;
    const FRAMES: usize = 30;
    const WARMUP: usize = 8;

    let midnight_tick = 0u64;
    let midnight_field = CloudField::sample(spec, midnight_tick, [centre.0, centre.1]);
    let conditions: [(&str, u64, CloudField); 4] = [
        ("noon storm", noon_tick, clone_field(field)),
        ("noon no-storm", noon_tick, without_storm(field)),
        ("midnight storm", midnight_tick, clone_field(&midnight_field)),
        ("midnight no-storm", midnight_tick, without_storm(&midnight_field)),
    ];
    let inputs = SkyInputs::default();
    let peak = skylight::peak_sun_luminance(spec, inputs);
    let readback = device.create_buffer(&wgpu::BufferDescriptor {
        label: Some("cloud-frame-cost readback"),
        size: (WIDTH * 4 * HEIGHT) as u64,
        usage: wgpu::BufferUsages::COPY_DST | wgpu::BufferUsages::MAP_READ,
        mapped_at_creation: false,
    });
    let mut sky_models: [Option<skylight::SkyModel>; 2] = [None, None];
    for (tick, slot) in [(noon_tick, 0usize), (midnight_tick, 1usize)] {
        let daylight = skylight::daylight_of(spec, tick, inputs, 0).expect("an atmosphere");
        let air = voxel_client::sun::air_at(spec, 0.0, 0.0, tick);
        sky_models[slot] = Some(skylight::SkyModel::of(
            &daylight.sky,
            &air,
            peak,
            &voxel_shapers::sky::moon_position(spec, tick, 0),
        ));
    }
    for (label, tick, condition_field) in &conditions {
        let cubes = CloudCubes::build(condition_field, eye, pixel_angle as f64);
        let storm_cells = field
            .columns
            .iter()
            .filter(|c| c[0] > 0.0 && f64::from(c[2]) > TROPOPAUSE_M + 1.0)
            .count();
        let column_count = condition_field
            .columns
            .iter()
            .filter(|c| c[0] > 0.0)
            .count();
        let scene = bare.clone().with_clouds(&cubes);
        let slot = if *tick == noon_tick { 0 } else { 1 };
        if let Some(model) = &sky_models[slot] {
            world.write_sky_model(model);
        }
        let mut draw_one = |timed: bool| -> f64 {
            let started = Instant::now();
            let mut encoder = device.create_command_encoder(&wgpu::CommandEncoderDescriptor {
                label: Some("cloud-frame-cost"),
            });
            world.draw(&mut encoder, target, depth_view, resolve, &scene, camera, pixel_angle);
            encoder.copy_texture_to_buffer(
                wgpu::TexelCopyTextureInfo {
                    texture: colour,
                    mip_level: 0,
                    origin: wgpu::Origin3d::ZERO,
                    aspect: wgpu::TextureAspect::All,
                },
                wgpu::TexelCopyBufferInfo {
                    buffer: &readback,
                    layout: wgpu::TexelCopyBufferLayout {
                        offset: 0,
                        bytes_per_row: Some(WIDTH * 4),
                        rows_per_image: Some(HEIGHT),
                    },
                },
                wgpu::Extent3d {
                    width: WIDTH,
                    height: HEIGHT,
                    depth_or_array_layers: 1,
                },
            );
            queue.submit(Some(encoder.finish()));
            let slice = readback.slice(..);
            let (sender, receiver) = std::sync::mpsc::channel();
            slice.map_async(wgpu::MapMode::Read, move |result| {
                let _ = sender.send(result);
            });
            device
                .poll(wgpu::PollType::Wait {
                    submission_index: None,
                    timeout: None,
                })
                .expect("the readback poll");
            receiver.recv().expect("the map callback").expect("the map");
            readback.unmap();
            if timed {
                started.elapsed().as_secs_f64() * 1000.0
            } else {
                0.0
            }
        };
        for _ in 0..WARMUP {
            draw_one(false);
        }
        let mut medians = Vec::with_capacity(BATCHES);
        for _ in 0..BATCHES {
            let mut ms: Vec<f64> = (0..FRAMES).map(|_| draw_one(true)).collect();
            medians.push(median(&mut ms));
        }
        let frame_ms = median(&mut medians);
        println!(
            "frame cost — {label}: {frame_ms:.2} ms median ({:.1} fps) at {WIDTH}x{HEIGHT}; {column_count} cloudy column(s), {storm_cells} storm column(s) in the source field, {} octree cells, {} records",
            1000.0 / frame_ms,
            cubes.cells,
            cubes.records.len()
        );
    }
}

/// Copy the field's texel columns and slab for a baseline built from the same seed and tick.
fn clone_field(field: &CloudField) -> CloudField {
    CloudField {
        origin_m: field.origin_m,
        columns: field.columns.clone(),
        slab_base_m: field.slab_base_m,
        slab_top_m: field.slab_top_m,
        cloudy: field.cloudy,
        filled_micros: field.filled_micros,
    }
}

/// The same field with every column whose top rises above the tropopause removed — the ordinary
/// cloud sky at the same seed, tick, camera and lattice, with no storm towers or anvils.
fn without_storm(field: &CloudField) -> CloudField {
    let mut out = clone_field(field);
    let mut cloudy = 0usize;
    for c in &mut out.columns {
        if c[0] > 0.0 && f64::from(c[2]) > TROPOPAUSE_M + 1.0 {
            *c = [0.0, 0.0, 0.0, c[3]];
        }
        if c[0] > 0.0 {
            cloudy += 1;
        }
    }
    out.cloudy = cloudy;
    out
}

fn median(values: &mut [f64]) -> f64 {
    values.sort_by(|a, b| a.partial_cmp(b).expect("finite milliseconds"));
    let middle = values.len() / 2;
    if values.len() % 2 == 0 {
        (values[middle - 1] + values[middle]) / 2.0
    } else {
        values[middle]
    }
}

/// Project a world point through the frame's own camera to a pixel centre, or `None` behind it.
fn project(camera: &Camera, point: [f64; 3], width: u32, height: u32) -> Option<(f64, f64)> {
    let m = camera.view_projection();
    let rel = [
        point[0] - camera.position_m[0],
        point[1] - camera.position_m[1],
        point[2] - camera.position_m[2],
    ];
    let mut clip = [0.0f64; 4];
    for (row, cell) in clip.iter_mut().enumerate() {
        *cell = (0..4)
            .map(|k| m[k][row] as f64 * if k == 3 { 1.0 } else { rel[k] })
            .sum();
    }
    if clip[3] <= 0.0 {
        return None;
    }
    let ndc_x = clip[0] / clip[3];
    let ndc_y = clip[1] / clip[3];
    Some((
        (ndc_x * 0.5 + 0.5) * width as f64,
        (0.5 - ndc_y * 0.5) * height as f64,
    ))
}

fn read_back(device: &wgpu::Device, queue: &wgpu::Queue, texture: &wgpu::Texture) -> Vec<u8> {
    let bytes_per_row = WIDTH * 4;
    let readback = device.create_buffer(&wgpu::BufferDescriptor {
        label: Some("cloud-storm-shot readback"),
        size: (bytes_per_row * HEIGHT) as u64,
        usage: wgpu::BufferUsages::COPY_DST | wgpu::BufferUsages::MAP_READ,
        mapped_at_creation: false,
    });
    let mut encoder = device.create_command_encoder(&wgpu::CommandEncoderDescriptor {
        label: Some("readback"),
    });
    encoder.copy_texture_to_buffer(
        wgpu::TexelCopyTextureInfo {
            texture,
            mip_level: 0,
            origin: wgpu::Origin3d::ZERO,
            aspect: wgpu::TextureAspect::All,
        },
        wgpu::TexelCopyBufferInfo {
            buffer: &readback,
            layout: wgpu::TexelCopyBufferLayout {
                offset: 0,
                bytes_per_row: Some(bytes_per_row),
                rows_per_image: Some(HEIGHT),
            },
        },
        wgpu::Extent3d {
            width: WIDTH,
            height: HEIGHT,
            depth_or_array_layers: 1,
        },
    );
    queue.submit(Some(encoder.finish()));
    let slice = readback.slice(..);
    let (sender, receiver) = std::sync::mpsc::channel();
    slice.map_async(wgpu::MapMode::Read, move |result| {
        let _ = sender.send(result);
    });
    device
        .poll(wgpu::PollType::Wait {
            submission_index: None,
            timeout: None,
        })
        .expect("the readback poll");
    receiver.recv().expect("the map callback").expect("the map");
    let pixels: Vec<u8> = slice.get_mapped_range().expect("the mapped range").to_vec();
    readback.unmap();
    let mut rgba = Vec::with_capacity(pixels.len());
    for pixel in pixels.as_chunks::<4>().0 {
        rgba.extend_from_slice(&[pixel[2], pixel[1], pixel[0], 255]);
    }
    rgba
}

fn write_png(path: &str, rgba: &[u8]) {
    let file = std::fs::File::create(path).expect("a file to write the picture into");
    let mut png = png::Encoder::new(std::io::BufWriter::new(file), WIDTH, HEIGHT);
    png.set_color(png::ColorType::Rgba);
    png.set_depth(png::BitDepth::Eight);
    png.write_header()
        .expect("a PNG header")
        .write_image_data(rgba)
        .expect("the pixels");
}
