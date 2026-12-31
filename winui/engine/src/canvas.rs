pub use ecolor::Color32;
pub use emath::{Pos2, Vec2, pos2, vec2};
use serde::Serialize;
use std::cell::RefCell;

pub struct Stroke(f32, Color32);

impl Stroke {
    pub fn new(width: f32, color: Color32) -> Self {
        Self(width, color)
    }
}

#[derive(Serialize)]
pub struct Primitive {
    x: f32,
    y: f32,
    end_x: f32,
    end_y: f32,
    radius: f32,
    width: f32,
    argb: u32,
}

#[derive(Default)]
pub struct Painter(RefCell<Vec<Primitive>>);

impl Painter {
    pub fn finish(self) -> Vec<Primitive> {
        self.0.into_inner()
    }

    fn add(&self, start: Pos2, end: Pos2, radius: f32, stroke: Stroke) {
        let [r, g, b, a] = stroke.1.to_srgba_unmultiplied();
        if a == 0 {
            return;
        }
        self.0.borrow_mut().push(Primitive {
            x: start.x,
            y: start.y,
            end_x: end.x,
            end_y: end.y,
            radius,
            width: stroke.0,
            argb: u32::from_be_bytes([a, r, g, b]),
        });
    }

    pub fn circle_filled(&self, p: Pos2, radius: f32, color: Color32) {
        self.add(p, p, radius, Stroke(0., color));
    }

    pub fn circle_stroke(&self, p: Pos2, radius: f32, stroke: Stroke) {
        self.add(p, p, radius, stroke);
    }

    pub fn line_segment(&self, [a, b]: [Pos2; 2], stroke: Stroke) {
        self.add(a, b, 0., stroke);
    }
}
