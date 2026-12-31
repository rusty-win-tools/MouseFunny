use anyhow::{Context, Result, anyhow, bail, ensure};
use rusty_mousefunny_engine::{
    canvas::{Painter, Primitive, Vec2, pos2},
    looks::{Brush, Effect, GALLERY, Library, Look, MAX_LOOKS, Theme},
    overlay::{DURATIONS, SHORTCUT, Session},
    trail::Trail,
};
use serde::Deserialize;
use serde_json::{Value, json};
use std::{f32::consts::TAU, time::Instant};

#[derive(Default)]
pub struct Engine {
    session: Option<Session>,
    start: Option<Instant>,
    trail: Trail,
    previous: Option<(Brush, bool)>,
}

#[derive(Deserialize)]
struct Frame {
    look: Look,
    reduced: bool,
    width: f32,
    height: f32,
    demo: bool,
    pointer: Option<[f32; 2]>,
    reset: bool,
}

fn validate(look: Look) -> Result<()> {
    ensure!(
        (15..=100).contains(&look.intensity)
            && (50..=160).contains(&look.size)
            && (200..=1400).contains(&look.tail_ms),
        "Check the trail controls."
    );
    Ok(())
}

fn approved_session(request: &Value) -> Result<(Brush, u64)> {
    ensure!(
        request["confirmed"] == true,
        "Confirm one desktop session first."
    );
    let seconds = request["seconds"].as_u64().context("Select a duration.")?;
    ensure!(DURATIONS.contains(&seconds), "Select a listed duration.");
    let reduced = request["reduced"]
        .as_bool()
        .context("Review the motion setting first.")?;
    let look = serde_json::from_value(request["look"].clone())?;
    validate(look)?;
    Ok((Brush { look, reduced }, seconds))
}

fn paint(trail: &Trail, brush: Brush, now: f64) -> Vec<Primitive> {
    let painter = Painter::default();
    trail.draw(brush, now, Vec2::ZERO, |mark| mark.paint(&painter));
    painter.finish()
}

fn proof(brush: Brush, width: f32, height: f32) -> Vec<Primitive> {
    let mut trail = Trail::default();
    let now = brush.lifetime() * 0.83;
    for i in 0..=64 {
        let t = i as f32 / 64.;
        let point = pos2(
            width * 0.5 + (t - 0.5) * (width * 0.77).min(320.),
            height * 0.5 + (t * TAU + 0.52).sin() * (height * 0.24).min(58.),
        );
        trail.step(brush, f64::from(t) * now, Some(point));
    }
    paint(&trail, brush, now)
}

fn card(name: &str, look: Look, reduced: bool) -> Value {
    json!({"name":name, "look":look, "effect":look.effect.name(),
        "proof":proof(Brush { look, reduced }, 260., 100.)})
}

fn edit_library(library: &mut Library, request: &Value) -> Result<()> {
    let name = request["name"].as_str().context("Name this look.")?;
    let look: Look = serde_json::from_value(request["look"].clone())?;
    if request["op"] == "save" {
        return library.add(name, look).map_err(|e| anyhow!(e));
    }
    ensure!(
        request["op"] == "delete" && request["confirmed"] == true,
        "Confirm removing the saved look first."
    );
    let index = library
        .0
        .iter()
        .position(|item| item.name == name && item.look == look)
        .context("This look has changed. Reload the Look book.")?;
    library.0.remove(index);
    Ok(())
}

impl Engine {
    fn frame(&mut self, frame: Frame, now: f64) -> Result<Value> {
        let Frame {
            look,
            reduced,
            width,
            height,
            demo,
            pointer,
            reset,
        } = frame;
        validate(look)?;
        ensure!(
            (1. ..=32768.).contains(&width) && (1. ..=32768.).contains(&height),
            "Canvas is unavailable."
        );
        let brush = Brush { look, reduced };
        let demo = demo && !reduced;
        let previous = self.previous.replace((brush, demo));
        if reset || previous != self.previous {
            self.trail = Trail::default();
        }
        let point = if demo {
            let t = (now % 300.) as f32 * TAU / 5.;
            Some(pos2(
                width * (0.5 + 0.34 * t.sin()),
                height * (0.5 + 0.24 * (2. * t).sin()),
            ))
        } else {
            pointer
                .filter(|[x, y]| (0. ..=width).contains(x) && (0. ..=height).contains(y))
                .map(|[x, y]| pos2(x, y))
        };
        self.trail.step(brush, now, point);
        let active = self.trail.active();
        let marks = if !active && point.is_none() {
            proof(brush, width, height)
        } else {
            paint(&self.trail, brush, now)
        };
        let marker = if demo {
            point.map(|p| [p.x, p.y])
        } else {
            None
        };
        Ok(json!({"active":active || demo, "marks":marks, "marker":marker}))
    }

    fn status(&mut self) -> Value {
        if let Some(outcome) = self.session.as_mut().and_then(Session::finished) {
            self.session = None;
            return match outcome {
                Ok(message) => json!({"active":false,"message":message}),
                Err(error) => json!({"active":false,"error":error}),
            };
        }
        if let Some(session) = &self.session {
            let (seconds, fraction) = session.remaining();
            json!({"active":true,"state":session.status(),"seconds":seconds,"fraction":fraction,
                "effect":session.brush.look.effect.name()})
        } else {
            json!({"active":false})
        }
    }

    pub fn handle(&mut self, request: &Value) -> Result<Value> {
        let reduced = request["reduced"].as_bool().unwrap_or_default();
        match request["op"].as_str() {
            Some("collection") => Ok(json!({
                "gallery":GALLERY.map(|(name,look)| card(name,look,reduced)),
                "effects":Effect::ALL.map(|effect| json!({"id":effect,"name":effect.name()})),
                "themes":Theme::ALL.map(Theme::name), "limit":MAX_LOOKS, "durations":DURATIONS, "shortcut":SHORTCUT,
            })),
            Some("folder") => Ok(json!({"path":crate::data_dir()?})),
            Some("library" | "save" | "delete") => {
                let dir = crate::data_dir()?;
                let read = || {
                    Library::read(&dir)
                        .map_err(|e| anyhow!("Looks are protected from changes: {e}"))
                };
                let mut library = read()?;
                if request["op"] != "library" {
                    let old = library.clone();
                    edit_library(&mut library, request)?;
                    ensure!(
                        read()? == old,
                        "Looks were edited elsewhere. Refresh and try again."
                    );
                    library.write(&dir).map_err(|e| anyhow!(e))?;
                }
                Ok(Value::Array(
                    library
                        .0
                        .iter()
                        .map(|entry| card(&entry.name, entry.look, reduced))
                        .collect(),
                ))
            }
            Some("frame") => {
                let now = self
                    .start
                    .get_or_insert_with(Instant::now)
                    .elapsed()
                    .as_secs_f64();
                self.frame(serde_json::from_value(request.clone())?, now)
            }
            Some("start") => {
                ensure!(self.session.is_none(), "A session is already running.");
                let (brush, seconds) = approved_session(request)?;
                self.session = Some(Session::start(brush, seconds).map_err(|e| anyhow!(e))?);
                Ok(self.status())
            }
            Some("stop") => {
                if let Some(session) = &self.session {
                    session.stop();
                }
                Ok(self.status())
            }
            Some("status") => Ok(self.status()),
            _ => bail!("Unknown trail action."),
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn desktop_is_opt_in_and_rejects_an_unbounded_duration_before_startup() {
        let mut request = json!({"op":"start","seconds":15,"look":GALLERY[0].1,"reduced":true});
        assert!(approved_session(&request).is_err());
        request["confirmed"] = json!(true);
        let (brush, seconds) = approved_session(&request).unwrap();
        assert!(brush.reduced && brush.look == GALLERY[0].1 && seconds == 15);
        request["seconds"] = json!(500);
        assert!(approved_session(&request).is_err());
        request["seconds"] = json!(30);
        request["reduced"] = Value::Null;
        assert!(approved_session(&request).is_err());
    }

    #[test]
    fn reduced_mode_suppresses_demo_and_canvas_positions_expire() {
        let frame = |pointer| Frame {
            look: GALLERY[1].1,
            reduced: true,
            demo: true,
            pointer,
            width: 400.,
            height: 300.,
            reset: false,
        };
        let mut engine = Engine::default();
        let drawn = engine.frame(frame(Some([100., 100.])), 1.).unwrap();
        assert!(!drawn["marks"].as_array().unwrap().is_empty());
        assert!(drawn["marker"].is_null());
        let expired = engine.frame(frame(None), 1.19).unwrap();
        assert_eq!(expired["active"], false);
        let demo = engine
            .frame(
                Frame {
                    reduced: false,
                    ..frame(None)
                },
                5.,
            )
            .unwrap();
        assert!(demo["marker"].is_array());
        assert!(engine.session.is_none());
    }

    #[test]
    fn removing_an_outdated_look_cannot_delete_a_newer_design() {
        let mut library = Library::default();
        library.add("My look", GALLERY[2].1).unwrap();
        assert!(
            edit_library(
                &mut library,
                &json!({"op":"delete","name":"My look","look":GALLERY[0].1,"confirmed":true})
            )
            .is_err()
        );
        assert!(
            edit_library(
                &mut library,
                &json!({"op":"delete","name":"My look","look":GALLERY[2].1})
            )
            .is_err()
        );
        assert_eq!(library.0.len(), 1);
        edit_library(
            &mut library,
            &json!({"op":"delete","name":"My look","look":GALLERY[2].1,"confirmed":true}),
        )
        .unwrap();
        assert!(library.0.is_empty());
    }
}
