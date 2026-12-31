use std::{fs, io, path::Path};

#[path = r"..\..\..\src\looks.rs"]
pub mod looks;
#[path = r"..\..\..\src\overlay.rs"]
pub mod overlay;
#[path = r"..\..\..\src\trail.rs"]
pub mod trail;

// The shared trail paints three vector primitives. Adapt them to WinUI, without
// a second UI runtime or any pixels from the desktop crossing the process boundary.
extern crate self as pulse_ui;
pub mod canvas;
pub use canvas as egui;

pub fn save(path: &Path, bytes: impl AsRef<[u8]>) -> io::Result<()> {
    let pending = path.with_added_extension(format!("pending-{}", std::process::id()));
    fs::write(&pending, bytes)?;
    fs::rename(pending, path)
}
