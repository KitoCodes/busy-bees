import AppKit

/// The bee in the menu bar. The shape tells the state, because macOS picks the colour:
/// wings folded when nobody works, wings up when someone does, an exclamation mark when you are needed.
enum MenuBarGlyph {
    enum Look: CaseIterable { case resting, working, needsYou, confused }

    static func look(for mood: PanelState.Mood) -> Look {
        switch mood {
        case .empty, .resting: .resting
        case .working: .working
        case .needsYou: .needsYou
        case .confused: .confused
        }
    }

    static func image(_ look: Look) -> NSImage {
        let image = NSImage(size: NSSize(width: 20, height: 18), flipped: true) { _ in
            draw(look)
            return true
        }
        image.isTemplate = true
        return image
    }

    private static func draw(_ look: Look) {
        guard let context = NSGraphicsContext.current else { return }
        NSColor.black.setFill()
        NSColor.black.setStroke()

        switch look {
        case .resting:
            wing(x: 10.5, y: 5.6, angle: 72)
        case .working:
            wing(x: 8.2, y: 4.4, angle: -14)
            wing(x: 12.6, y: 4.6, angle: 26)
        case .needsYou:
            capsule(x: 9, y: 0.2, width: 2.2, height: 4)
            capsule(x: 9, y: 5, width: 2.2, height: 2.2)
        case .confused:
            let mark = NSAttributedString(string: "?", attributes: [.font: NSFont.systemFont(ofSize: 9, weight: .heavy)])
            mark.draw(at: NSPoint(x: 7.4, y: -2.2))
        }

        let body = NSRect(x: 2, y: 8, width: 15, height: 9)
        // A thin gap keeps the wings apart from the body.
        context.compositingOperation = .destinationOut
        NSBezierPath(roundedRect: body.insetBy(dx: -1, dy: -1), xRadius: 5.5, yRadius: 5.5).fill()
        context.compositingOperation = .sourceOver
        NSBezierPath(roundedRect: body, xRadius: 4.5, yRadius: 4.5).fill()
        let sting = NSBezierPath()
        sting.move(to: NSPoint(x: 16.4, y: 10.9))
        sting.line(to: NSPoint(x: 19.4, y: 12.5))
        sting.line(to: NSPoint(x: 16.4, y: 14.1))
        sting.close()
        sting.fill()

        context.compositingOperation = .destinationOut
        for x in [9.2, 12.6] { NSBezierPath(rect: NSRect(x: x, y: 7.5, width: 1.6, height: 10)).fill() }
        if look == .resting {
            capsule(x: 4.2, y: 12.2, width: 3, height: 1.3)
        } else {
            capsule(x: 5, y: 10.4, width: 1.8, height: 3)
        }
        context.compositingOperation = .sourceOver
    }

    private static func wing(x: Double, y: Double, angle: Double) {
        let path = NSBezierPath(ovalIn: NSRect(x: -2.2, y: -4, width: 4.4, height: 8))
        let turn = NSAffineTransform()
        turn.translateX(by: x, yBy: y)
        turn.rotate(byDegrees: angle)
        path.transform(using: turn as AffineTransform)
        path.lineWidth = 1.4
        path.stroke()
    }

    private static func capsule(x: Double, y: Double, width: Double, height: Double) {
        let radius = min(width, height) / 2
        NSBezierPath(roundedRect: NSRect(x: x, y: y, width: width, height: height), xRadius: radius, yRadius: radius).fill()
    }
}
