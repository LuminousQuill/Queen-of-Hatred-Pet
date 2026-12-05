import AppKit

private func +(lhs: NSPoint, rhs: NSPoint) -> NSPoint { NSPoint(x: lhs.x + rhs.x, y: lhs.y + rhs.y) }
private func -(lhs: NSPoint, rhs: NSPoint) -> NSPoint { NSPoint(x: lhs.x - rhs.x, y: lhs.y - rhs.y) }
private func *(lhs: NSPoint, rhs: CGFloat) -> NSPoint { NSPoint(x: lhs.x * rhs, y: lhs.y * rhs) }
private func magnitude(_ p: NSPoint) -> CGFloat { hypot(p.x, p.y) }
private func clamp(_ x: CGFloat, _ low: CGFloat, _ high: CGFloat) -> CGFloat {
    low <= high ? min(high, max(low, x)) : (low + high) / 2
}
private func smooth(_ x: CGFloat) -> CGFloat {
    let t = clamp(x, 0, 1)
    return t * t * (3 - 2 * t)
}
private func wrapped(_ angle: CGFloat) -> CGFloat { atan2(sin(angle), cos(angle)) }
private func rotated(_ p: NSPoint, _ angle: CGFloat) -> NSPoint {
    NSPoint(x: cos(angle) * p.x - sin(angle) * p.y, y: sin(angle) * p.x + cos(angle) * p.y)
}
private func centered(_ center: NSPoint, _ width: CGFloat, _ height: CGFloat) -> NSRect {
    NSRect(x: center.x - width / 2, y: center.y - height / 2, width: width, height: height)
}

private final class SceneView: NSView {
    var paint: ((CGContext, NSRect) -> Void)?
    var press: ((NSPoint) -> Void)?
    var drag: ((NSPoint) -> Void)?
    var release: ((NSPoint) -> Void)?
    var context: (() -> NSMenu?)?
    override var isOpaque: Bool { false }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override func draw(_ dirtyRect: NSRect) {
        guard let graphics = NSGraphicsContext.current?.cgContext else { return }
        graphics.clear(dirtyRect)
        paint?(graphics, bounds)
    }
    private func screenPoint(for event: NSEvent) -> NSPoint {
        window?.convertPoint(toScreen: event.locationInWindow) ?? NSEvent.mouseLocation
    }
    override func mouseDown(with event: NSEvent) { press?(screenPoint(for: event)) }
    override func mouseDragged(with event: NSEvent) { drag?(screenPoint(for: event)) }
    override func mouseUp(with event: NSEvent) { release?(screenPoint(for: event)) }
    override func rightMouseDown(with event: NSEvent) {
        if let menu = context?() { NSMenu.popUpContextMenu(menu, with: event, for: self) }
    }
}

private final class SceneLayer {
    let panel: NSPanel
    let view: SceneView

    init(owner: NSPanel, interactive: Bool = true) {
        let frame = NSRect(x: 0, y: 0, width: 32, height: 32)
        view = SceneView(frame: frame)
        panel = NSPanel(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: true)
        panel.backgroundColor = .clear
        panel.isOpaque = false
        panel.hasShadow = false
        panel.hidesOnDeactivate = false
        panel.isReleasedWhenClosed = false
        panel.level = owner.level
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        panel.ignoresMouseEvents = !interactive
        panel.contentView = view
    }

    func place(_ frame: NSRect, owner: NSPanel, visible: Bool = true) {
        if panel.level != owner.level { panel.level = owner.level }
        guard visible, owner.isVisible else {
            if panel.isVisible { panel.orderOut(nil) }
            return
        }
        if panel.frame != frame { panel.setFrame(frame, display: false) }
        view.needsDisplay = true
        if !panel.isVisible { panel.orderFrontRegardless() }
    }

    deinit { panel.close() }
}

private final class StaffArt {
    let image: NSImage
    let width: Int
    let height: Int
    let rgba: [UInt8]

    init?(_ url: URL) {
        guard let image = NSImage(contentsOf: url),
              let bitmap = image.cgImage(forProposedRect: nil, context: nil, hints: nil) else { return nil }
        self.image = image
        let w = bitmap.width, h = bitmap.height
        width = w
        height = h
        var pixels = [UInt8](repeating: 0, count: w * h * 4)
        let rendered = pixels.withUnsafeMutableBytes { buffer -> Bool in
            guard let graphics = CGContext(data: buffer.baseAddress, width: w, height: h, bitsPerComponent: 8,
                                           bytesPerRow: w * 4, space: CGColorSpaceCreateDeviceRGB(),
                                           bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
                                               | CGBitmapInfo.byteOrder32Big.rawValue) else { return false }
            graphics.draw(bitmap, in: CGRect(x: 0, y: 0, width: w, height: h))
            return true
        }
        guard rendered else { return nil }
        rgba = pixels
    }

    func hit(_ p: NSPoint, in size: NSSize) -> Bool {
        let u = p.x / size.width + 0.5, v = 0.5 - p.y / size.height
        guard u >= 0, u < 1, v >= 0, v < 1 else { return false }
        return rgba[(Int(v * CGFloat(height)) * width + Int(u * CGFloat(width))) * 4 + 3] >= 9
    }
}

private struct SceneDrag {
    var position: NSPoint = .zero
    var velocity: NSPoint = .zero
    var target: NSPoint?
    var released: Bool { target == nil && magnitude(velocity) > 1.4 }

    mutating func begin(_ point: NSPoint) {
        position = point
        target = point
        velocity = .zero
    }

    mutating func advance(_ dt: CGFloat) {
        var left = dt
        while left > 0.000001 {
            let step = min(left, 1 / 120)
            left -= step
            if let target = target {
                let force = (target - position) * 236 - velocity * 24
                velocity = velocity + force * (step * min(1, 5300 / max(1, magnitude(force))))
                position = position + velocity * step
            } else {
                let decay = exp(-44 * step)
                position = position + velocity * ((1 - decay) / 44)
                velocity = velocity * decay
            }
        }
    }

    mutating func stop() {
        target = nil
        velocity = .zero
    }
}

private func reachable(_ point: NSPoint, radius: CGFloat, areas: [NSRect]) -> NSPoint {
    if covered(centered(point, radius * 2, radius * 2), by: areas) { return point }
    return areas.map { area in
        NSPoint(x: clamp(point.x, area.minX + radius, area.maxX - radius),
                y: clamp(point.y, area.minY + radius, area.maxY - radius))
    }.min { magnitude($0 - point) < magnitude($1 - point) } ?? point
}

private func covered(_ footprint: NSRect, by areas: [NSRect]) -> Bool {
    var total: CGFloat = 0
    for area in areas {
        let intersection = footprint.intersection(area)
        if !intersection.isNull { total += intersection.width * intersection.height }
    }
    return total + 0.0001 >= footprint.width * footprint.height
}

private func stepStar(center: inout NSPoint, velocity: inout NSPoint, dt: CGFloat,
                      radius: CGFloat, areas: [NSRect]) {
    center = reachable(center, radius: radius, areas: areas)
    let steps = max(1, Int(ceil(dt * max(abs(velocity.x), abs(velocity.y)) / radius)))
    for _ in 0..<steps {
        for horizontal in [true, false] {
            let speed = (horizontal ? velocity.x : velocity.y) * dt / CGFloat(steps)
            let delta = horizontal ? NSPoint(x: speed, y: 0) : NSPoint(x: 0, y: speed)
            let footprint = centered(center, radius * 2, radius * 2)
            if covered(footprint.union(footprint.offsetBy(dx: delta.x, dy: delta.y)), by: areas) {
                center = center + delta
                continue
            }
            var low: CGFloat = 0, high: CGFloat = 1
            for _ in 0..<12 {
                let middle = (low + high) / 2
                let part = delta * middle
                if covered(footprint.union(footprint.offsetBy(dx: part.x, dy: part.y)), by: areas) { low = middle }
                else { high = middle }
            }
            center = center + delta * low
            if horizontal { velocity.x *= -1 } else { velocity.y *= -1 }
            let rebound = center - delta * (1 - low)
            if covered(centered(rebound, radius * 2, radius * 2), by: areas) { center = rebound }
        }
    }
}

private let rose = CGColor(red: 1, green: 0.39, blue: 0.77, alpha: 1)
private let pearl = CGColor(red: 1, green: 0.97, blue: 0.99, alpha: 1)
private let lavender = CGColor(red: 0.84, green: 0.69, blue: 1, alpha: 1)

private func gradient(_ colors: [CGColor], locations: [CGFloat]) -> CGGradient? {
    CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(), colors: colors as CFArray, locations: locations)
}

private func glow(_ g: CGContext, at p: NSPoint, radius: CGFloat, color: CGColor) {
    guard radius > 0, let clear = color.copy(alpha: 0),
          let light = gradient([color, clear], locations: [0, 1]) else { return }
    g.drawRadialGradient(light, startCenter: p, startRadius: 0, endCenter: p, endRadius: radius, options: [])
}

private func glint(_ g: CGContext, at p: NSPoint, radius: CGFloat, color: CGColor) {
    g.setFillColor(color)
    g.beginPath()
    g.move(to: NSPoint(x: p.x, y: p.y + radius))
    g.addQuadCurve(to: NSPoint(x: p.x + radius * 0.70, y: p.y), control: NSPoint(x: p.x + radius * 0.12, y: p.y + radius * 0.10))
    g.addQuadCurve(to: NSPoint(x: p.x, y: p.y - radius), control: NSPoint(x: p.x + radius * 0.12, y: p.y - radius * 0.10))
    g.addQuadCurve(to: NSPoint(x: p.x - radius * 0.70, y: p.y), control: NSPoint(x: p.x - radius * 0.12, y: p.y - radius * 0.10))
    g.addQuadCurve(to: NSPoint(x: p.x, y: p.y + radius), control: NSPoint(x: p.x - radius * 0.12, y: p.y + radius * 0.10))
    g.closePath()
    g.fillPath()
}

private func fivePointStar(_ radius: CGFloat) -> CGPath {
    let path = CGMutablePath()
    for i in 0..<10 {
        let angle = CGFloat.pi / 2 + CGFloat(i) * .pi / 5
        let length = i.isMultiple(of: 2) ? radius : radius * 0.46
        let point = NSPoint(x: cos(angle) * length, y: sin(angle) * length)
        if i == 0 { path.move(to: point) } else { path.addLine(to: point) }
    }
    path.closeSubpath()
    return path
}

private final class SceneStar {
    enum Kind { case bright, dim, insight(reward: Int, dim: Bool) }

    let layer: SceneLayer
    let kind: Kind
    let radius: CGFloat
    var center: NSPoint
    var velocity: NSPoint
    var age: CGFloat = 0
    var flash: CGFloat?
    var dim: Bool {
        switch kind {
        case .bright: return false
        case .dim: return true
        case .insight(_, let dim): return dim
        }
    }
    private var form: CGFloat { dim ? smooth((age + 2 * (flash ?? 0)) / 1.12) : 1 }
    private var angle: CGFloat { (age + (flash ?? 0)) * (dim ? 0.87 : 1.48) }
    private var flashDuration: CGFloat { dim ? 0.98 : 0.64 }
    var expired: Bool {
        if let flash = flash { return flash >= flashDuration }
        switch kind {
        case .bright: return age >= 18
        case .dim: return false
        case .insight: return age >= 15
        }
    }

    init(owner: NSPanel, kind: Kind, center: NSPoint, velocity: NSPoint = .zero, radius: CGFloat) {
        layer = SceneLayer(owner: owner)
        self.kind = kind
        self.center = center
        self.velocity = velocity
        self.radius = radius
        layer.view.paint = { [weak self] graphics, bounds in
            graphics.translateBy(x: bounds.midX, y: bounds.midY)
            self?.draw(graphics)
        }
    }

    func hit(_ point: NSPoint) -> Bool {
        flash == nil && fivePointStar(radius * form).contains(rotated(point - center, -angle))
    }

    func tick(_ dt: CGFloat, areas: [NSRect], owner: NSPanel) {
        if let flash = flash { self.flash = flash + dt } else {
            age += dt
            if case .bright = kind {
                stepStar(center: &center, velocity: &velocity, dt: dt, radius: radius, areas: areas)
            }
        }
        if expired { layer.panel.orderOut(nil); return }
        layer.place(centered(center, radius * 7, radius * 7), owner: owner)
        layer.panel.ignoresMouseEvents = !hit(NSEvent.mouseLocation)
    }

    private func draw(_ g: CGContext) {
        let r = radius * form
        let pulse = (1 + sin(age * 3.8)) / 2
        let glowing = !dim || flash != nil
        let edge = glowing ? CGColor(red: 0.70, green: 0.39, blue: 0.26, alpha: 1)
            : CGColor(red: 0.29, green: 0.21, blue: 0.40, alpha: 1)
        let core = glowing ? CGColor(red: 1, green: 0.85, blue: 0.43, alpha: 1) : lavender
        let flashPhase = (flash ?? 0) / flashDuration
        let fading: CGFloat
        switch kind {
        case .dim: fading = 1
        case .bright: fading = clamp((18 - age) / 0.6, 0, 1)
        case .insight: fading = 1
        }
        g.setAlpha(flash == nil ? fading : 1 - smooth(flashPhase))
        if dim && age < 1.12, flash == nil {
            for i in 0..<7 {
                let a = CGFloat(i) * 2.39996 - age * 2.7
                let reach = (1 - age / 1.12) * radius * (1.26 + 0.08 * CGFloat(i % 4))
                glint(g, at: NSPoint(x: cos(a) * reach, y: sin(a) * reach * 0.76),
                      radius: radius * 0.13 * sin(.pi * age / 1.12), color: lavender)
            }
        }
        let light = core.copy(alpha: 0.75) ?? core
        glow(g, at: .zero, radius: r * (1.6 + pulse * 0.18) + 12 * sin(flashPhase * .pi), color: light)
        if flash != nil {
            g.setStrokeColor(core)
            g.setLineWidth(1.4)
            let burst = radius * (0.9 + 2 * smooth(flashPhase))
            g.strokeEllipse(in: centered(.zero, burst * 2, burst * 2))
            for i in 0..<8 {
                let a = CGFloat(i) * .pi / 4
                glint(g, at: NSPoint(x: cos(a) * burst, y: sin(a) * burst), radius: 2 + 3 * sin(.pi * flashPhase), color: core)
            }
        }
        g.saveGState()
        g.rotate(by: angle)
        let star = fivePointStar(r * (1 + 0.32 * sin(.pi * flashPhase)))
        g.addPath(star)
        g.clip()
        let start = glowing ? CGColor(red: 1, green: 0.99, blue: 0.72, alpha: 1)
            : CGColor(red: 0.76, green: 0.71, blue: 0.88, alpha: 1)
        if let fill = gradient([start, edge], locations: [0, 1]) {
            g.drawLinearGradient(fill, start: NSPoint(x: 0, y: r), end: NSPoint(x: 0, y: -r), options: [])
        }
        glint(g, at: NSPoint(x: -r * 0.18, y: r * 0.38), radius: r * 0.25, color: pearl)
        g.restoreGState()
        g.rotate(by: angle)
        g.addPath(star)
        g.setStrokeColor(edge)
        g.setLineWidth(max(0.75, radius * 0.065))
        g.strokePath()
    }
}


private final class SceneStaff {
    let layer: SceneLayer
    let art: StaffArt
    let ego: Bool
    var center: NSPoint = .zero
    var angle: CGFloat = 0
    var scale: CGFloat = 1
    var alpha: CGFloat = 1
    var reveal: CGFloat?
    var returnAge: CGFloat?
    var ready = false
    var pressedAt: NSPoint?
    var held = false
    var motion = SceneDrag()
    var dragOrigin: NSPoint = .zero
    var velocity: NSPoint = .zero
    var previousPointer: NSPoint = .zero
    var previousMove: TimeInterval = 0

    var size: NSSize {
        let width: CGFloat = ego ? 278 : 70
        return NSSize(width: width * scale, height: width * scale * CGFloat(art.height) / CGFloat(art.width))
    }
    var tipOffset: NSPoint {
        ego ? NSPoint(x: size.width * (95 / 1774.0 - 0.5), y: size.height * (0.5 - 441 / 887.0))
            : NSPoint(x: 0, y: size.height * 0.49)
    }
    var tip: NSPoint { center + rotated(tipOffset, angle) }

    init(owner: NSPanel, art: StaffArt, ego: Bool) {
        layer = SceneLayer(owner: owner)
        self.art = art
        self.ego = ego
        layer.view.paint = { [weak self] graphics, bounds in self?.draw(graphics, bounds: bounds) }
    }

    func hit(_ point: NSPoint, gripOnly: Bool) -> Bool {
        guard alpha > 0.04, returnAge == nil else { return false }
        let local = rotated(point - center, -angle)
        if gripOnly {
            return local.x >= size.width * 0.19 && local.x <= size.width * 0.48 && abs(local.y) <= size.height * 0.093
        }
        if let reveal = reveal, local.x / size.width + 0.5 < revealFront(reveal) { return false }
        return art.hit(local, in: size)
    }

    func place(owner: NSPanel, visible: Bool, gripOnly: Bool = false) {
        let span = ceil(hypot(size.width, size.height)) + 24 * scale
        layer.place(centered(center, span, span), owner: owner, visible: visible && alpha > 0.01)
        let pointer = NSEvent.mouseLocation
        let acceptsMouse = hit(pointer, gripOnly: false) || (gripOnly && hit(pointer, gripOnly: true))
        layer.panel.ignoresMouseEvents = !visible || (pressedAt == nil && !acceptsMouse)
    }

    private func revealFront(_ age: CGFloat) -> CGFloat { 1.07 - 1.16 * smooth((age - 0.09) / 1.13) }

    private func draw(_ g: CGContext, bounds: NSRect) {
        g.translateBy(x: bounds.midX, y: bounds.midY)
        g.rotate(by: angle)
        g.interpolationQuality = .high
        let frame = centered(.zero, size.width, size.height)
        g.saveGState()
        let transition = returnAge ?? reveal
        let returning = returnAge != nil
        let front = transition.map { returning ? 1.09 - 1.19 * smooth($0 / 0.90) : revealFront($0) }
        if let front = front {
            let x = frame.minX + size.width * front
            let clip = returning ? NSRect(x: frame.minX, y: frame.minY, width: max(0, x - frame.minX), height: frame.height)
                : NSRect(x: x, y: frame.minY, width: max(0, frame.maxX - x), height: frame.height)
            g.clip(to: clip)
        }
        art.image.draw(in: frame, from: .zero, operation: .sourceOver, fraction: alpha)
        g.restoreGState()
        guard let age = transition, let front = front else { return }
        let build = smooth(age / (returning ? 0.10 : 0.21))
        let fade = 1 - smooth((age - (returning ? 0.72 : 1.12)) / (returning ? 0.20 : 0.38))
        let x = frame.minX + size.width * front
        let radius = (18 + 23 * sin(.pi * smooth(age / 1.32))) * scale * build
        g.setAlpha(build * fade)
        glow(g, at: NSPoint(x: x, y: 0), radius: radius * 1.5, color: rose)
        g.setStrokeColor(rose)
        g.setLineWidth(1.7 * scale)
        g.strokeEllipse(in: centered(NSPoint(x: x, y: 0), 12 * scale, radius * 2))
        g.setStrokeColor(pearl)
        g.setLineWidth(scale)
        g.strokeEllipse(in: centered(NSPoint(x: x + 2 * scale, y: 0), 8 * scale, radius * 1.6))
        for i in 0..<12 {
            let a = CGFloat(i) * 2.39996 + age * 3.4
            let drift = (CGFloat(i) * 0.237 + age * 1.5).truncatingRemainder(dividingBy: 1)
            let location = NSPoint(x: x + (returning ? -1 : 1) * (8 + 24 * drift) * scale,
                                   y: cos(a) * (radius + CGFloat(3 + 4 * (i % 3)) * scale))
            glint(g, at: location, radius: (1.3 + 2.6 * (1 - drift)) * scale * build, color: pearl)
        }
        let flash = returning ? smooth((age - 0.55) / 0.23) * (1 - smooth((age - 0.84) / 0.38))
            : smooth((age - 0.88) / 0.24) * (1 - smooth((age - 1.14) / 0.51))
        g.setAlpha(flash)
        let highlight = NSPoint(x: frame.width * -0.29, y: 0)
        glow(g, at: highlight, radius: 39 * scale, color: rose)
        glint(g, at: highlight, radius: 17 * scale, color: pearl)
    }
}

private struct MagicClock {
    static let starts: [CGFloat] = [0, 3.2, 12.1, 22.5, 34.6, 38.4, 46.8]
    static let beamStart: CGFloat = 2.8
    static let beamRelease: CGFloat = 6.35
    static let beamEnd: CGFloat = 7.3
    var elapsed: CGFloat = 0
    var stage: Int { Self.starts.lastIndex { elapsed >= $0 } ?? 0 }
    var age: CGFloat { elapsed - Self.starts[stage] }
    var finished: Bool { elapsed >= 46.8 }

    func rise(_ level: Int, _ duration: CGFloat) -> CGFloat {
        smooth((elapsed - Self.starts[level]) / (1.55 * duration))
    }
}

private final class SceneMagic {
    private let seals: [CGImage]
    private let aura = gradient([
        CGColor(red: 0.95, green: 0.24, blue: 0.69, alpha: 0),
        CGColor(red: 1, green: 0.50, blue: 0.84, alpha: 0.12),
        CGColor(red: 1, green: 0.64, blue: 0.89, alpha: 0.72),
        CGColor(red: 1, green: 0.83, blue: 0.96, alpha: 0.86),
        CGColor(red: 1, green: 0.64, blue: 0.89, alpha: 0.72),
        CGColor(red: 1, green: 0.50, blue: 0.84, alpha: 0.12),
        CGColor(red: 0.95, green: 0.24, blue: 0.69, alpha: 0)
    ], locations: [0, 0.17, 0.37, 0.5, 0.63, 0.83, 1])
    private let core = gradient([
        CGColor(red: 1, green: 0.58, blue: 0.87, alpha: 0), pearl, pearl,
        CGColor(red: 1, green: 0.58, blue: 0.87, alpha: 0)
    ], locations: [0, 0.32, 0.68, 1])
    var hasSealArt: Bool { seals.count == 18 }

    init(assets: URL) {
        let image = NSImage(contentsOf: assets.appendingPathComponent("love-hate-seals.png"))
        if let atlas = image?.cgImage(forProposedRect: nil, context: nil, hints: nil) {
            let tile = atlas.width / 6
            seals = (0..<18).compactMap {
                atlas.cropping(to: CGRect(x: ($0 % 6) * tile, y: ($0 / 6) * tile, width: tile, height: tile))
            }
        } else { seals = [] }
    }

    private func image(_ g: CGContext, _ index: Int, _ size: NSSize, turn: CGFloat = 0,
                       at p: NSPoint = .zero) {
        guard seals.indices.contains(index) else { return }
        g.saveGState()
        g.translateBy(x: p.x, y: p.y)
        g.rotate(by: turn)
        g.draw(seals[index], in: centered(.zero, size.width, size.height))
        g.restoreGState()
    }

    private func wheel(_ g: CGContext, _ index: Int, _ diameter: CGFloat, _ turn: CGFloat) {
        image(g, index, NSSize(width: diameter, height: diameter), turn: turn)
    }

    private func seal(_ g: CGContext, level: Int, x: CGFloat, radius: CGFloat, progress: CGFloat,
                      elapsed: CGFloat) {
        guard progress > 0 else { return }
        g.saveGState()
        g.translateBy(x: x, y: 0)
        g.setAlpha(progress)
        let turn = elapsed * 2 * .pi / 21
        let grow = radius * (0.69 + 0.31 * progress) / 100
        g.scaleBy(x: grow * (level == 3 ? 1 : 0.55), y: grow)
        glow(g, at: .zero, radius: level == 3 ? 95 : 124, color: rose.copy(alpha: 0.48) ?? rose)
        if level == 3 {
            image(g, 10, NSSize(width: 130, height: 196))
            image(g, 11, NSSize(width: 118, height: 204), at: NSPoint(x: 0, y: 4))
            image(g, 12, NSSize(width: 111, height: 202))
            image(g, 13, NSSize(width: 48, height: 80), at: NSPoint(x: 0, y: -10))
            image(g, 14, NSSize(width: 43, height: 75), turn: turn)
            glint(g, at: NSPoint(x: 0, y: 81), radius: 4 + 4 * abs(sin(elapsed * 1.5)), color: pearl)
        } else if level == 2 {
            wheel(g, 6, 202, -turn); wheel(g, 7, 174, turn)
            wheel(g, 8, 105, -turn); wheel(g, 9, 76, turn)
        } else {
            wheel(g, 3, 249, 0); wheel(g, 0, 194, -turn)
            wheel(g, 1, 158, turn); wheel(g, 4, 181, turn)
            wheel(g, 15, 137, 0); wheel(g, 2, 98, 0); wheel(g, 5, 153, 0)
            g.setStrokeColor(CGColor(red: 0.65, green: 1, blue: 1, alpha: 0.84))
            g.setLineWidth(2)
            g.strokeEllipse(in: centered(.zero, 72, 72))
        }
        g.restoreGState()
    }

    private func sealTravel(_ level: Int, _ age: CGFloat) -> CGFloat {
        let t = age - MagicClock.beamStart - CGFloat(3 - level) * 0.055
        let impact = smooth(t / 0.11) * (1 - smooth((t - 0.14) / 0.34))
        let rebound = smooth((t - 0.23) / 0.20) * (1 - smooth((t - 0.48) / 0.32))
        let brace = smooth(t / 0.24) * (1 - smooth((age - MagicClock.beamRelease) / 0.52))
        return CGFloat(3 + 3 * level * level) * (-impact + 0.19 * rebound - 0.17 * brace)
    }

    private func band(_ g: CGContext, _ gradient: CGGradient?, from x: CGFloat, to end: CGFloat, width: CGFloat) {
        guard let gradient = gradient, end > x, width > 0 else { return }
        g.saveGState()
        g.clip(to: NSRect(x: x, y: -width, width: end - x, height: 2 * width))
        g.drawLinearGradient(gradient, start: NSPoint(x: x, y: -width), end: NSPoint(x: x, y: width), options: [])
        g.restoreGState()
    }

    func beam(_ g: CGContext, front: CGFloat, edge: CGFloat, shot: CGFloat, hold: CGFloat, fade: CGFloat) {
        guard shot > 0, shot < hold + fade, edge > front else { return }
        let remaining = shot - hold
        let opacity = 1 - smooth(remaining / fade)
        let extent = (edge - front + 8) * smooth(shot / 0.14)
        let power = (0.88 + 0.31 * exp(-shot * 4)) * (1 - 0.83 * smooth(remaining / 0.58))
        let height = 44 * power
        g.saveGState()
        g.translateBy(x: front, y: 0)
        g.setAlpha(opacity)
        band(g, aura, from: 0, to: extent, width: height * 2.9)
        band(g, core, from: 0, to: extent, width: height * 0.78)
        glow(g, at: .zero, radius: 132 * power, color: rose.copy(alpha: 0.83) ?? rose)
        glint(g, at: .zero, radius: (48 + 11 * sin(shot * 18)) * power, color: pearl)
        for i in 0..<8 {
            let phase = (shot * 1.65 + CGFloat(i) * 0.136).truncatingRemainder(dividingBy: 1)
            let x = extent * phase
            let y = (i.isMultiple(of: 2) ? 1.0 : -1.0) * (height * 0.75 + sin(.pi * phase) * 26)
            g.setAlpha(opacity * sin(.pi * phase))
            g.setLineWidth(CGFloat(1 + i % 3))
            g.setStrokeColor(i.isMultiple(of: 2) ? pearl : lavender)
            g.move(to: NSPoint(x: x, y: y))
            g.addLine(to: NSPoint(x: min(extent, x + CGFloat(79 + i * 6)), y: y * 0.72))
            g.strokePath()
            glint(g, at: NSPoint(x: x, y: y), radius: CGFloat(3 + i % 4), color: pearl)
        }
        g.restoreGState()
    }

    func cast(_ g: CGContext, _ clock: MagicClock, edge: CGFloat, back: CGFloat,
              continuation: Bool = false, spacingEdge: CGFloat? = nil) {
        guard !clock.finished, edge > 0 else { return }
        let stage = clock.stage, age = clock.age
        let firing = stage == 5
        let shot = age - MagicClock.beamStart
        let ending = firing ? 1 - smooth((age - MagicClock.beamRelease) / (MagicClock.beamEnd - MagicClock.beamRelease)) : 1
        let spacing = min(1, (spacingEdge ?? edge) / 555)
        let gather = clock.rise(4, 0.70)
        let entrance = [clock.rise(1, 0.60), clock.rise(2, 0.68), clock.rise(3, 0.74)]
        let first = (136 - 22 * gather + (firing ? sealTravel(1, age) : 0)) * spacing
        let second = (254 - 37 * gather + (firing ? sealTravel(2, age) : 0)) * spacing
        let front = (407 - 57 * gather + (firing ? sealTravel(3, age) : 0)) * spacing
        if firing && shot > 0 && ending > 0 {
            g.saveGState()
            g.setAlpha(0.36 * smooth(shot / 0.11) * (0.25 + 0.75 * exp(-shot * 1.7)) * ending)
            band(g, aura, from: -back, to: edge, width: 74)
            g.restoreGState()
        }
        if !continuation {
            g.saveGState()
            g.setAlpha(ending * smooth(clock.elapsed / 0.32))
            for i in 0..<14 {
                let phase = (clock.elapsed / 4.2 + CGFloat(i) * 0.618).truncatingRemainder(dividingBy: 1)
                let theta = (CGFloat(i) * 0.39 + phase) * 2 * .pi
                let position = NSPoint(x: (-65 + 193 * phase) * spacing,
                                       y: sin(theta) * (24 + 22 * (1 - phase)) + cos(CGFloat(i) * 2.4) * 22)
                g.setAlpha(ending * sin(.pi * phase) * (0.24 + 0.17 * (entrance[0] + entrance[1] + entrance[2])))
                glint(g, at: position, radius: 1.1 + 1.6 * phase, color: pearl)
            }
            g.restoreGState()
            if stage == 4 { heart(g, at: .zero, radius: 25 + 17 * sin(age * 2), alpha: sin(.pi * age / 3.8)) }
        }
        g.saveGState()
        g.setAlpha(ending)
        seal(g, level: 1, x: first, radius: 93, progress: entrance[0] * ending, elapsed: clock.elapsed)
        seal(g, level: 2, x: second, radius: 134, progress: entrance[1] * ending, elapsed: clock.elapsed)
        seal(g, level: 3, x: front, radius: 173 * (1 + 0.14 * gather), progress: entrance[2] * ending, elapsed: clock.elapsed)
        g.restoreGState()
        if firing {
            beam(g, front: front, edge: edge, shot: shot,
                 hold: MagicClock.beamRelease - MagicClock.beamStart, fade: MagicClock.beamEnd - MagicClock.beamRelease)
        }
    }

    func heart(_ g: CGContext, at center: NSPoint, radius: CGFloat, alpha: CGFloat) {
        guard radius > 0, alpha > 0 else { return }
        g.saveGState()
        g.setAlpha(alpha)
        glow(g, at: center, radius: radius * 1.65, color: rose.copy(alpha: 0.68) ?? rose)
        g.beginPath()
        for i in 0..<40 {
            let a = CGFloat(i) * .pi / 20
            let point = center + NSPoint(x: radius * pow(sin(a), 3),
                y: radius * (13 * cos(a) - 5 * cos(2 * a) - 2 * cos(3 * a) - cos(4 * a)) / 16)
            if i == 0 { g.move(to: point) } else { g.addLine(to: point) }
        }
        g.closePath()
        g.setFillColor(rose)
        g.setStrokeColor(pearl)
        g.setLineWidth(max(1, radius * 0.045))
        g.drawPath(using: .fillStroke)
        g.restoreGState()
    }

    func loveShot(_ g: CGContext, age: CGFloat, reach: CGFloat) {
        func position(_ t: CGFloat) -> NSPoint {
            let u = clamp(t / 0.70, 0, 1)
            return NSPoint(x: reach * u * (1.20 - 0.20 * u), y: -min(13, reach * 0.04) * sin(.pi * u))
        }
        let gold = CGColor(red: 1, green: 0.87, blue: 0.20, alpha: 1)
        let cyan = CGColor(red: 0.44, green: 0.96, blue: 0.98, alpha: 1)
        let burst = clamp((age - 0.65) / 0.23, 0, 1)
        let fade = 1 - burst
        if age < 0.15 {
            let u = age / 0.15
            g.setAlpha(1 - u)
            g.setStrokeColor(rose)
            g.setLineWidth(3 - 2.6 * u)
            g.strokeEllipse(in: centered(.zero, 8 + 34 * u, 14 + 42 * u))
            glint(g, at: .zero, radius: 9 + 13 * u, color: pearl)
        }
        let point = position(age)
        for i in 0..<5 {
            let lag = CGFloat(1 + i) * 0.034
            if age < lag { break }
            var tail = position(age - lag)
            tail.y += sin(14 * age + CGFloat(i) * 2.4) * (2 + CGFloat(i) * 1.4) * min(1, age * 6)
            g.setAlpha((0.81 - CGFloat(i) * 0.11) * fade)
            if i == 1 || i == 4 {
                glint(g, at: tail, radius: 3.2 + CGFloat(i) * 0.48, color: i == 1 ? cyan : gold)
            } else {
                g.setFillColor(i == 3 ? gold : rose)
                g.fillEllipse(in: centered(tail, 10.8 - CGFloat(i) * 1.24, 4.8 - CGFloat(i) * 0.52))
            }
        }
        g.translateBy(x: point.x, y: point.y)
        if burst > 0 {
            for i in 0..<7 {
                let angle = CGFloat(i) * 2 * .pi / 7 + 0.19
                let p = NSPoint(x: cos(angle) * (10 + 27 * burst), y: sin(angle) * (6 + 21 * burst))
                glint(g, at: p, radius: CGFloat(2 + i % 3) * fade, color: i.isMultiple(of: 2) ? gold : cyan)
            }
        }
        g.setAlpha(fade)
        let size = (0.52 + 0.48 * min(1, age / 0.075)) * (1 - 0.68 * burst)
        g.scaleBy(x: size, y: size)
        glow(g, at: .zero, radius: 32, color: gold.copy(alpha: 0.62) ?? gold)
        g.rotate(by: (13 - age * 161) * .pi / 180)
        g.addPath(fivePointStar(20))
        g.setFillColor(gold)
        g.setStrokeColor(CGColor(red: 0.73, green: 0.35, blue: 0.21, alpha: 1))
        g.setLineWidth(1.6)
        g.drawPath(using: .fillStroke)
        glint(g, at: NSPoint(x: -4, y: 4), radius: 5.8, color: pearl)
    }
}


final class PetWorld: NSObject {
    var onAction: ((String, String) -> Void)?
    var petAnchor: (() -> NSPoint)?
    var petFootOffset: (() -> CGFloat)?
    var motionPoint: ((NSPoint) -> NSPoint)?
    var motionCanvas: (() -> NSRect)?
    var castOrigin: (() -> NSPoint?)?
    var shotOrigin: (() -> NSPoint?)?
    var dimHand: (() -> NSPoint?)?
    var wandPose: (() -> (center: NSPoint, angle: CGFloat, opacity: CGFloat)?)?
    var hasRequiredArt: Bool { staff != nil && egoArt != nil && magic.hasSealArt }

    private weak var panel: NSPanel?
    private let magic: SceneMagic
    private let egoArt: StaffArt?
    private var staff: SceneStaff?
    private var ego: SceneStaff?
    private var stars: [SceneStar] = []
    private var effects: [SceneLayer] = []
    private var effectFrames: [NSRect] = []
    private var workAreas: [NSRect] = []
    private var fullAreas: [NSRect] = []
    private var life: CGFloat = 0
    private var refreshScreens: CGFloat = 0
    private var drag = SceneDrag()
    private var grounded = true
    private var facing: CGFloat = 1
    private var scale: CGFloat = 1
    private var phase = "human"
    private var clip = "Idle"
    private var clipAge: CGFloat = 0
    private var castStage = 0
    private var castStageAge: CGFloat = 0
    private var mood = 10
    private var pressure = false
    private var busy = false
    private var panelOpen = false
    private var autoMove = true
    private var focused = false
    private var destination: NSPoint?
    private var turnRemaining: CGFloat = 0
    private var pursuit = false
    private var reaction: CGFloat = 0
    private var settled: CGFloat = 0
    private var leadOffset: NSPoint = .zero
    private var previousHome: NSPoint?
    private var previousBody: NSPoint?
    private var egoClock: MagicClock?
    private var egoPivot: NSPoint = .zero
    private var egoAim: CGFloat = 0
    private var egoBearing: CGFloat = 0
    private var egoHoverBase: NSPoint = .zero
    private var capturedShot: NSPoint?
    private var wasDropped = false

    init(panel: NSPanel, assets: URL) {
        self.panel = panel
        egoArt = StaffArt(assets.appendingPathComponent("ego-wand.png"))
        magic = SceneMagic(assets: assets)
        if let normal = StaffArt(assets.appendingPathComponent("wand.png")) {
            staff = SceneStaff(owner: panel, art: normal, ego: false)
        }
        super.init()
        measureScreens()
        staff?.layer.view.press = { [weak self] point in self?.pressStaff(point) }
        staff?.layer.view.drag = { [weak self] point in self?.dragStaff(point) }
        staff?.layer.view.release = { [weak self] point in self?.releaseStaff(point) }
        staff?.layer.view.context = { [weak self] in self?.send("panel", "open"); return nil }
    }

    func handle(_ event: String, _ value: String) {
        switch event {
        case "stars": updateStars(value)
        case "ego":
            if value == "extract" { extractEgo() }
            if value == "return" { returnEgo() }
        case "roam":
            if value == "move" { startRoam() }
        case "clip":
            clip = value
            clipAge = 0
            capturedShot = nil
        case "clipAge": if let number = Double(value) { clipAge = CGFloat(number) }
        case "castStage":
            let stages = ["Chant", "ChargeOne", "ChargeTwo", "ChargeThree", "HeartPose", "Fire", "CatchBreath"]
            castStage = stages.firstIndex(of: value) ?? 0
            castStageAge = 0
        case "castStageAge": if let number = Double(value) { castStageAge = CGFloat(number) }
        case "phase": phase = value.lowercased()
        case "mood": mood = Int(value) ?? mood
        case "grounded": grounded = value == "true"
        case "pressure": pressure = value == "true"
        case "busy": busy = value == "true"
        case "panel": panelOpen = value == "true"
        case "focus": focused = value == "true"
        case "autoMove": autoMove = value == "true"
        case "pinned": break  // The owner supplies the actual window level.
        case "facing": facing = value == "-1" ? -1 : 1
        case "size":
            if let index = Int(value), [0, 1, 2].contains(index) { scale = [0.75, 1, 1.30][index] }
        default: break
        }
    }

    func beginPetDrag() {
        guard let panel = panel else { return }
        stopPursuit()
        destination = nil
        drag.begin(panel.frame.origin)
        setGrounded(false)
    }

    func movePetDrag(to origin: NSPoint) {
        guard drag.target != nil else { return }
        drag.target = constrainPet(origin)
    }

    func endPetDrag() {
        guard drag.target != nil else { return }
        drag.target = nil
        let position = drag.position
        let support = supportLevel(position)
        if let support = support { drag.position.y = support }
        movePet(to: drag.position)
        setGrounded(support != nil)
        wasDropped = true
    }

    func tick(_ elapsed: Double) {
        guard let panel = panel else { return }
        let dt = CGFloat(max(0, min(0.12, elapsed)))
        life += dt
        clipAge += dt
        castStageAge += dt
        refreshScreens -= dt
        if refreshScreens <= 0 { measureScreens() }
        advancePet(dt)
        advanceStaff(dt)
        advanceEgo(dt)
        positionStars(dt)
        positionEffects(panel)
    }

    private func send(_ kind: String, _ value: String) { onAction?(kind, value) }

    private var anchor: NSPoint {
        if let p = petAnchor?() { return p }
        guard let frame = panel?.frame else { return .zero }
        return NSPoint(x: frame.midX, y: frame.midY)
    }

    private var footOffset: CGFloat { petFootOffset?() ?? 0 }

    private func measureScreens() {
        workAreas = NSScreen.screens.map { $0.visibleFrame }
        fullAreas = NSScreen.screens.map { $0.frame }
        if workAreas.isEmpty, let frame = panel?.frame {
            workAreas = [frame]
            fullAreas = [frame]
        }
        refreshScreens = 1
    }

    private func work(at point: NSPoint) -> NSRect {
        if let found = workAreas.firstIndex(where: { $0.contains(point) }) { return workAreas[found] }
        if let index = fullAreas.firstIndex(where: { $0.contains(point) }) { return workAreas[index] }
        return workAreas.min {
            magnitude(reachable(point, radius: 0, areas: [$0]) - point)
                < magnitude(reachable(point, radius: 0, areas: [$1]) - point)
        } ?? .zero
    }

    private func supportLevel(_ origin: NSPoint) -> CGFloat? {
        guard let panel = panel else { return nil }
        let foot = NSPoint(x: origin.x + anchor.x - panel.frame.minX, y: origin.y + footOffset)
        let area = work(at: foot)
        let band = grounded ? max(60, area.height * 0.06) : max(44, area.height * 0.045)
        guard foot.x >= area.minX, foot.x <= area.maxX,
              abs(foot.y - area.minY) <= band * scale else { return nil }
        return area.minY - footOffset
    }

    private func constrainPet(_ origin: NSPoint) -> NSPoint {
        guard let panel = panel else { return origin }
        let offset = anchor - panel.frame.origin
        let center = origin + offset
        return reachable(center, radius: 18, areas: workAreas) - offset
    }

    private func setGrounded(_ value: Bool) {
        guard value != grounded else { return }
        grounded = value
        send("grounded", value ? "true" : "false")
    }

    private func orient(_ direction: CGFloat) -> Bool {
        guard direction != facing else { return false }
        facing = direction
        send("facing", direction < 0 ? "-1" : "1")
        return true
    }

    private func movePet(to origin: NSPoint) {
        if panel?.frame.origin != origin { panel?.setFrameOrigin(origin) }
    }

    private func startRoam() {
        guard let frame = panel?.frame, destination == nil, drag.target == nil, !pursuit,
              autoMove, !panelOpen, !focused, !pressure, !busy else { return }
        let available = work(at: anchor)
        let across = CGFloat.random(in: 65...180) * scale
        let heading: CGFloat = Int.random(in: 0...3) == 0 ? -facing : facing
        let xInset = min(frame.width * 0.26, 79 * scale)
        let offset = anchor - frame.origin
        let left = available.minX + xInset - offset.x
        let right = available.maxX - xInset - offset.x
        var x = frame.minX + heading * across
        if x < left || x > right { x = frame.minX - heading * across }
        var point = NSPoint(x: clamp(x, left, right), y: frame.minY)
        if !grounded {
            let up: CGFloat = Bool.random() ? 1 : -1
            let dy = CGFloat.random(in: 30...105) * up * scale
            let body = NSRect(x: anchor.x - xInset, y: frame.minY + footOffset,
                              width: xInset * 2, height: max(32, frame.height - footOffset - 34 * scale))
            if covered(body, by: workAreas) {
                let travel = NSPoint(x: across * heading, y: dy)
                point = flightTarget(from: frame.origin, body: body, delta: travel)
                if magnitude(point - frame.origin) < 12 * scale {
                    point = flightTarget(from: frame.origin, body: body, delta: travel * -1)
                }
            } else {
                let lo = available.minY + 18 * scale - footOffset
                let hi = available.maxY - frame.height + 34 * scale
                point.y = clamp(frame.minY + dy, lo, hi)
            }
        }
        guard magnitude(point - frame.origin) >= 2 else { return }
        destination = point
        if orient(point.x < frame.minX ? -1 : 1), phase == "human" {
            turnRemaining = 0.40
            send("clip", grounded ? "Turn" : "TurnAir")
        } else {
            turnRemaining = 0
            send("clip", grounded ? "Walk" : "Fly")
        }
    }

    private func flightTarget(from start: NSPoint, body: NSRect, delta: NSPoint) -> NSPoint {
        var low: CGFloat = 0, high: CGFloat = 1
        for _ in 0..<12 {
            let fraction = (low + high) / 2
            let moved = delta * fraction
            if covered(body.union(body.offsetBy(dx: moved.x, dy: moved.y)), by: workAreas) { low = fraction }
            else { high = fraction }
        }
        return start + delta * low
    }

    private func advancePet(_ dt: CGFloat) {
        guard let frame = panel?.frame, phase == "human" || phase == "serpent" else {
            drag.stop()
            destination = nil
            stopPursuit()
            return
        }
        if drag.target != nil || drag.released || wasDropped {
            drag.advance(dt)
            let clamped = constrainPet(drag.position)
            if clamped.x != drag.position.x { drag.velocity.x = 0 }
            if clamped.y != drag.position.y { drag.velocity.y = 0 }
            drag.position = clamped
            if drag.target == nil {
                let support = supportLevel(clamped)
                if let support = support {
                    drag.position.y = support
                    drag.velocity.y = 0
                }
                setGrounded(support != nil)
            }
            movePet(to: drag.position)
            wasDropped = false
            return
        }
        if pursuit {
            if busy || pressure || phase != "human" || panelOpen { stopPursuit() }
            else { followStaff(dt) }
            return
        }
        guard let destination = destination else { return }
        guard autoMove, !busy, !panelOpen, !focused, !pressure,
              ["Walk", "Fly", "Turn", "TurnAir", "SerpentWalk", "SerpentFly"].contains(clip) else {
            self.destination = nil
            if !busy && !pressure && ["Walk", "Fly", "Turn", "TurnAir", "SerpentWalk", "SerpentFly"].contains(clip) {
                send("clip", "idle")
            }
            return
        }
        if turnRemaining > 0 {
            turnRemaining -= dt
            if turnRemaining <= 0 { send("clip", grounded ? "Walk" : "Fly") }
            return
        }
        let delta = destination - frame.origin
        let fullSpeed: CGFloat = grounded ? 32.6 : 58
        let speed = fullSpeed * (mood < 10 ? (grounded ? 0.62 : 0.58) : 1)
        let distance = min(magnitude(delta), dt * scale * speed)
        if magnitude(delta) < 1 || distance >= magnitude(delta) {
            movePet(to: destination)
            self.destination = nil
            send("clip", "idle")
        } else {
            movePet(to: frame.origin + delta * (distance / magnitude(delta)))
        }
    }

    private func pressStaff(_ point: NSPoint) {
        guard let staff = staff, staff.hit(point, gripOnly: false), phase == "human", !pressure else { return }
        staff.pressedAt = point
        staff.dragOrigin = staff.center
        staff.previousPointer = point
        staff.previousMove = ProcessInfo.processInfo.systemUptime
        staff.velocity = .zero
    }

    private func dragStaff(_ point: NSPoint) {
        guard let staff = staff, let pressedAt = staff.pressedAt else { return }
        let delta = point - pressedAt
        if !staff.held {
            guard magnitude(delta) > 5 else { return }
            staff.held = true
            send("wandHeld", "true")
            startPursuit(at: staff.center)
        }
        let now = ProcessInfo.processInfo.systemUptime
        let age = CGFloat(max(0.001, now - staff.previousMove))
        let raw = (point - staff.previousPointer) * (1 / age)
        let speed = raw * min(1, 1550 * scale / max(1, magnitude(raw)))
        staff.velocity = staff.velocity + (speed - staff.velocity) * (1 - exp(-age / 0.045))
        staff.center = reachable(staff.dragOrigin + delta, radius: 8, areas: workAreas)
        staff.previousPointer = point
        staff.previousMove = now
    }

    private func releaseStaff(_ point: NSPoint) {
        guard let staff = staff, staff.pressedAt != nil else { return }
        let held = staff.held
        if held && point != staff.previousPointer { dragStaff(point) }
        let slow = max(0, ProcessInfo.processInfo.systemUptime - staff.previousMove - 0.025)
        staff.velocity = staff.velocity * exp(-CGFloat(slow) / 0.045)
        staff.pressedAt = nil
        staff.held = false
        if held { send("wandHeld", "false") } else {
            stopPursuit()
            send("wandClick", "")
        }
    }

    private func startPursuit(at point: NSPoint) {
        guard !pressure, phase == "human" else { return }
        drag.stop()
        destination = nil
        let offset = point - anchor
        let direction: CGFloat = offset.x < 0 ? -1 : 1
        leadOffset = NSPoint(x: clamp(abs(offset.x), 88 * scale, 138 * scale),
                             y: clamp(offset.y, -42 * scale, 42 * scale))
        let turning = orient(direction)
        if panelOpen { send("panel", "close") }
        pursuit = true
        settled = 0
        reaction = 0.22
        turnRemaining = turning && !focused ? 0.40 : 0
        send("wandLeading", "true")
        if turnRemaining > 0 { send("clip", grounded ? "Turn" : "TurnAir") }
    }

    private func followStaff(_ dt: CGFloat) {
        guard let staff = staff, let frame = panel?.frame else { return }
        let relative = staff.center.x - anchor.x
        if abs(relative) > 40 * scale && orient(relative < 0 ? -1 : 1), !focused {
            turnRemaining = 0.40
            send("clip", grounded ? "Turn" : "TurnAir")
        }
        let offset = anchor - frame.origin
        let ready = NSPoint(x: leadOffset.x * facing, y: leadOffset.y)
        var target = constrainPet(staff.center - ready - offset)
        let level = supportLevel(target)
        if let level = level { target.y = level }
        let onGround = level != nil && abs(target.y - frame.minY) <= 1.5 * scale
        setGrounded(onGround)
        reaction -= dt
        if turnRemaining > 0 {
            turnRemaining -= dt
            return
        }
        if !focused { send("clip", onGround ? "FollowWandGround" : "FollowWandAir") }
        guard reaction <= 0 else { return }
        let delta = target - frame.origin
        let gap = magnitude(delta)
        var step = (gap + 24 * scale) * (1 - exp(-(mood < 10 && !onGround ? 2.2 : 3.8) * dt))
        if onGround { step = min(step, (mood < 10 ? 25 : 126) * scale * dt) }
        if gap <= step { movePet(to: target) }
        else { movePet(to: frame.origin + delta * (step / gap)) }
        settled = !staff.held && gap <= 3 * scale ? settled + dt : 0
        if settled >= 0.12 {
            setGrounded(level != nil)
            stopPursuit()
            send("clip", "idle")
        }
    }

    private func stopPursuit() {
        guard pursuit else { return }
        pursuit = false
        send("wandLeading", "false")
    }

    private func advanceStaff(_ dt: CGFloat) {
        guard let panel = panel, let staff = staff else { return }
        staff.scale = scale
        let fallback = anchor + NSPoint(x: 120 * facing * scale, y: scale * (8 + sin(life * 2) * 4))
        let pose = wandPose?()
        let home = reachable(pose?.center ?? fallback, radius: 8, areas: workAreas)
        let authored = pose?.angle ?? (sin(life * 1.7) * 0.06 * facing)
        let castWithHeldWand = ["LoveShot", "ScatterStars", "RepressHold"].contains(clip)
        let visible = phase == "human" && !castWithHeldWand && (!pressure || clip == "RepressCry") && clip != "Departure"
        let body = panel.frame.origin
        if !staff.ready {
            staff.center = home
            staff.angle = authored
            staff.ready = true
        } else if !visible {
            if staff.held { send("wandHeld", "false") }
            staff.pressedAt = nil
            staff.held = false
            staff.center = home
            staff.velocity = .zero
        } else if staff.pressedAt == nil {
            if pursuit {
                let decay = exp(-9 * dt)
                let point = staff.center + staff.velocity * ((1 - decay) / 9)
                staff.center = reachable(point, radius: 8, areas: workAreas)
                staff.velocity = staff.velocity * decay
            } else {
                if let previousHome = previousHome, let previousBody = previousBody, drag.target == nil {
                    staff.center = staff.center + (home - previousHome) - (body - previousBody)
                }
                let n = max(1, Int(ceil(dt * 120)))
                let step = dt / CGFloat(n)
                for _ in 0..<n {
                    staff.velocity = staff.velocity + ((home - staff.center) * 104 - staff.velocity * 14) * step
                    staff.center = staff.center + staff.velocity * step
                }
                staff.center = reachable(staff.center, radius: 8, areas: workAreas)
            }
        }
        let lean = clamp((home.x - staff.center.x) * 0.003 / scale, -0.28, 0.28)
        staff.angle += wrapped(authored + lean - staff.angle) * (1 - exp(-9 * dt))
        staff.alpha = pose?.opacity ?? 1
        staff.place(owner: panel, visible: visible)
        previousHome = home
        previousBody = body
    }


    private func insightCenter() -> NSPoint {
        let torso = motionPoint?(NSPoint(x: 167, y: 170)) ?? anchor
        let point = torso + NSPoint(x: 196 * scale * facing, y: 8 * scale)
        return reachable(point, radius: 68 * scale, areas: [work(at: torso)])
    }

    private func dimCenter() -> NSPoint {
        return dimHand?() ?? motionPoint?(NSPoint(x: 239, y: grounded ? 158 : 145))
            ?? (anchor + NSPoint(x: 40 * facing * scale, y: 22 * scale))
    }

    private func updateStars(_ event: String) {
        switch event {
        case "clear": stars.removeAll(); return
        case "hideDim":
            stars.removeAll { star in
                if case .dim = star.kind { return star.flash == nil }
                return false
            }
            return
        default: break
        }
        guard let panel = panel else { return }
        let words = event.split(separator: ":")
        guard words.count >= 2, let amount = Int(words[1]) else { return }
        switch words[0] {
        case "dim":
            updateStars("hideDim")
            addStar(SceneStar(owner: panel, kind: .dim, center: dimCenter(), radius: 18 * scale))
        case "focus":
            let dim = words.count >= 3 && words[2] == "dim"
            let radius: CGFloat = amount == 1 ? 17 : amount == 3 ? 27 : 39
            addStar(SceneStar(owner: panel, kind: .insight(reward: amount, dim: dim),
                              center: insightCenter(), radius: radius * scale))
        case "bright":
            let count = min(3, max(0, amount))
            let base = CGFloat.random(in: 0..<(2 * .pi))
            let from = shotOrigin?() ?? (anchor + NSPoint(x: 115 * scale * facing, y: 34 * scale))
            for i in 0..<count {
                let radius = CGFloat.random(in: 18.5...21) * scale
                let angle = base + 2 * .pi * (CGFloat(i) + CGFloat.random(in: 0...0.55)) / CGFloat(count)
                let speed = CGFloat.random(in: 81...135) * scale
                let velocity = NSPoint(x: cos(angle) * speed, y: sin(angle) * speed)
                addStar(SceneStar(owner: panel, kind: .bright, center: from, velocity: velocity, radius: radius))
            }
        default: break
        }
    }

    private func addStar(_ star: SceneStar) {
        guard let panel = panel else { return }
        star.center = reachable(star.center, radius: star.radius, areas: workAreas)
        stars.append(star)
        star.layer.view.press = { [weak self, weak star] point in
            guard let self = self, let star = star, star.hit(point) else { return }
            star.flash = 0
            switch star.kind {
            case .bright: self.send("collect", "1")
            case .dim: self.send("dimHit", "")
            case .insight(let reward, _): self.send("collect", String(reward))
            }
        }
        star.tick(0, areas: workAreas, owner: panel)
    }

    private func positionStars(_ dt: CGFloat) {
        guard let panel = panel else { return }
        for star in stars {
            if case .dim = star.kind, star.flash == nil { star.center = dimCenter() }
            star.tick(dt, areas: workAreas, owner: panel)
        }
        stars.removeAll { $0.expired }
    }

    private func extractEgo() {
        guard let panel = panel, let art = egoArt else { return }
        if let active = ego, active.returnAge == nil { return }
        let new = SceneStaff(owner: panel, art: art, ego: true)
        new.scale = scale
        new.angle = -.pi / 2
        new.reveal = 0
        let from = anchor
        let work = work(at: from)
        let direction: CGFloat = work.maxX - from.x > from.x - work.minX ? 1 : -1
        let near = from + NSPoint(x: direction * new.size.width * 0.67, y: 0)
        new.center = NSPoint(x: clamp(near.x, work.minX + new.size.height / 2 + 6, work.maxX - new.size.height / 2 - 6),
                             y: clamp(near.y, work.minY + new.size.width / 2 + 8, work.maxY - new.size.width / 2 - 8))
        new.motion.position = new.center
        egoHoverBase = new.center
        new.layer.view.press = { [weak self] in self?.pressEgo($0) }
        new.layer.view.drag = { [weak self] in self?.dragEgo($0) }
        new.layer.view.release = { [weak self] in self?.releaseEgo($0) }
        new.layer.view.context = { [weak self] in self?.egoMenu() }
        new.place(owner: panel, visible: true)
        ego = new
    }

    private func egoMenu() -> NSMenu? {
        guard let ego = ego, ego.returnAge == nil else { return nil }
        let menu = NSMenu()
        menu.autoenablesItems = false
        let perform = menu.addItem(withTitle: "以爱与憎之名", action: #selector(beginEgoCast), keyEquivalent: "")
        perform.target = self
        perform.isEnabled = egoClock == nil
        menu.addItem(withTitle: "放回", action: #selector(requestEgoReturn), keyEquivalent: "").target = self
        return menu
    }

    @objc private func requestEgoReturn() {
        returnEgo()
    }

    @objc private func beginEgoCast() {
        guard let ego = ego, ego.returnAge == nil, egoClock == nil else { return }
        ego.pressedAt = nil
        ego.held = false
        ego.reveal = nil
        ego.motion.stop()
        egoPivot = ego.tip
        egoAim = ego.angle
        egoClock = MagicClock()
        send("audio", "EgoLoveHate")
    }

    private func stopEgoCast() {
        guard egoClock != nil else { return }
        egoClock = nil
        if let ego = ego {
            ego.held = false
            ego.pressedAt = nil
            ego.motion.stop()
            ego.motion.position = ego.center
            egoHoverBase = ego.center
        }
        send("stopAudio", "EgoLoveHate")
    }

    private func returnEgo() {
        guard let ego = ego, ego.returnAge == nil else { return }
        stopEgoCast()
        ego.pressedAt = nil
        ego.motion.stop()
        ego.reveal = nil
        ego.returnAge = 0
    }

    private func pressEgo(_ point: NSPoint) {
        guard let ego = ego, ego.hit(point, gripOnly: egoClock != nil) else { return }
        ego.pressedAt = point
        ego.held = true
        if egoClock == nil {
            ego.dragOrigin = ego.center
            ego.motion.begin(ego.center)
        } else {
            egoAim = ego.angle
            egoBearing = atan2(point.y - egoPivot.y, point.x - egoPivot.x)
        }
    }

    private func dragEgo(_ point: NSPoint) {
        guard let ego = ego, let pressed = ego.pressedAt else { return }
        if let clock = egoClock {
            let distance = point - egoPivot
            guard magnitude(distance) > 4 else { return }
            let bearing = atan2(distance.y, distance.x)
            egoAim += (1 - CGFloat(clock.stage) * 0.10) * wrapped(bearing - egoBearing)
            egoBearing = bearing
        } else {
            ego.motion.target = reachable(ego.dragOrigin + (point - pressed), radius: 8, areas: workAreas)
        }
    }

    private func releaseEgo(_ point: NSPoint) {
        guard let ego = ego, ego.pressedAt != nil else { return }
        dragEgo(point)
        ego.pressedAt = nil
        ego.held = false
        ego.motion.target = nil
        egoAim = ego.angle
        egoHoverBase = ego.center
    }

    private func advanceEgo(_ dt: CGFloat) {
        guard let panel = panel, let ego = ego else { return }
        ego.scale = scale
        if let age = ego.returnAge {
            if age + dt >= 1.22 {
                ego.layer.panel.orderOut(nil)
                self.ego = nil
                send("egoReturn", "")
                return
            }
            ego.returnAge = age + dt
        } else if var clock = egoClock {
            clock.elapsed += dt
            if clock.finished { stopEgoCast() } else {
                egoClock = clock
                if ego.held {
                    let stage = CGFloat(clock.stage)
                    let limit = (4 * CGFloat.pi / 3) * pow(0.72, stage) * dt
                    let step = (egoAim - ego.angle) * (1 - exp(-(14 - 1.85 * stage) * dt))
                    ego.angle += clamp(step, -limit, limit)
                }
                ego.center = egoPivot - rotated(ego.tipOffset, ego.angle)
            }
        } else {
            ego.motion.advance(dt)
            let upright = -CGFloat.pi / 2
            let sway: CGFloat = ego.held ? 0 : 1
            let phase = life * 1.82
            let wander = NSPoint(x: 1.9 * sin(phase * 0.5), y: 5.6 * sin(phase)) * (scale * sway)
            if ego.held || ego.motion.released {
                egoHoverBase = reachable(ego.motion.position, radius: 8, areas: workAreas)
            }
            ego.center = reachable(egoHoverBase + wander, radius: 8, areas: workAreas)
            let target = upright + (0.06 * sway * sin(phase - 0.46)) - ego.motion.velocity.x * 0.00013
            ego.angle += wrapped(target - ego.angle) * (1 - exp(-5.6 * dt))
            if let reveal = ego.reveal { ego.reveal = reveal + dt < 1.65 ? reveal + dt : nil }
        }
        ego.place(owner: panel, visible: true, gripOnly: egoClock != nil)
    }

    private func edge(from origin: NSPoint, angle: CGFloat) -> CGFloat {
        let direction = NSPoint(x: cos(angle), y: sin(angle))
        let epsilon: CGFloat = 0.00001
        var intervals: [(start: CGFloat, end: CGFloat)] = []
        for screen in fullAreas {
            if abs(direction.x) < epsilon && (origin.x < screen.minX || origin.x > screen.maxX) { continue }
            if abs(direction.y) < epsilon && (origin.y < screen.minY || origin.y > screen.maxY) { continue }
            let x1 = abs(direction.x) < epsilon ? -CGFloat.infinity : (screen.minX - origin.x) / direction.x
            let x2 = abs(direction.x) < epsilon ? CGFloat.infinity : (screen.maxX - origin.x) / direction.x
            let y1 = abs(direction.y) < epsilon ? -CGFloat.infinity : (screen.minY - origin.y) / direction.y
            let y2 = abs(direction.y) < epsilon ? CGFloat.infinity : (screen.maxY - origin.y) / direction.y
            let start = max(min(x1, x2), min(y1, y2), 0)
            let end = min(max(x1, x2), max(y1, y2))
            if end > start { intervals.append((start, end)) }
        }
        var extent: CGFloat = 0
        for interval in intervals.sorted(by: { $0.start < $1.start }) where interval.start <= extent + 1 {
            extent = max(extent, interval.end)
        }
        return extent / scale
    }

    private var showsActorEffect: Bool {
        if clip.hasPrefix("LoveHate") { return castStage > 0 && castStage < 6 }
        if clip == "SerpentRay" { return clipAge >= 11.05 && clipAge < 16.05 }
        if clip == "LoveShot" { return clipAge >= 0.76 && clipAge < 1.64 }
        if clip == "ArcanaRhythm" { return clipAge >= 2.50 && clipAge < 2.90 }
        return false
    }

    private func positionEffects(_ panel: NSPanel) {
        let active = egoClock != nil || showsActorEffect
        if !active {
            for layer in effects where layer.panel.isVisible { layer.panel.orderOut(nil) }
            return
        }
        if clip == "LoveShot", clipAge >= 0.76, capturedShot == nil {
            capturedShot = shotOrigin?() ?? (anchor + NSPoint(x: 120 * facing * scale, y: 34 * scale))
            send("audio", "MoodStarAppears")
        }
        if effectFrames != fullAreas {
            effects = fullAreas.map { _ in SceneLayer(owner: panel, interactive: false) }
            effectFrames = fullAreas
            for (index, layer) in effects.enumerated() {
                layer.view.paint = { [weak self] graphics, _ in self?.drawEffects(graphics, screen: index) }
            }
        }
        for (layer, frame) in zip(effects, effectFrames) { layer.place(frame, owner: panel) }
    }

    private func drawEffects(_ g: CGContext, screen index: Int) {
        guard effectFrames.indices.contains(index) else { return }
        let screen = effectFrames[index]
        g.translateBy(x: -screen.minX, y: -screen.minY)
        g.interpolationQuality = .high
        if let clock = egoClock, let staff = ego {
            let aim = staff.angle + .pi
            let direction = edge(from: egoPivot, angle: aim)
            let back = edge(from: egoPivot, angle: aim + .pi)
            g.saveGState()
            g.translateBy(x: egoPivot.x, y: egoPivot.y)
            g.rotate(by: aim)
            g.scaleBy(x: scale, y: scale)
            magic.cast(g, clock, edge: direction, back: back)
            g.restoreGState()
        }
        guard showsActorEffect else { return }
        let aim: CGFloat = facing < 0 ? .pi : 0
        if clip == "LoveShot", let from = capturedShot {
            let length = max(0, min(620, edge(from: from, angle: aim) - 19))
            g.translateBy(x: from.x, y: from.y)
            g.scaleBy(x: facing * scale, y: scale)
            magic.loveShot(g, age: clipAge - 0.76, reach: length)
            return
        }
        let from = castOrigin?() ?? (anchor + NSPoint(x: 59 * scale * facing, y: 43 * scale))
        let travel = edge(from: from, angle: aim)
        let back = edge(from: from, angle: aim + .pi)
        let canvas = motionCanvas?()
        if let canvas = canvas {
            // The authored effect is already baked inside the artwork rectangle.
            g.beginPath()
            g.addRect(screen)
            let overlap = canvas.intersection(screen)
            if !overlap.isNull { g.addRect(overlap) }
            g.clip(using: .evenOdd)
        }
        g.translateBy(x: from.x, y: from.y)
        g.scaleBy(x: facing * scale, y: scale)
        if clip.hasPrefix("LoveHate") {
            let bakedEdge = canvas.map { (facing > 0 ? $0.maxX - from.x : from.x - $0.minX) / scale }
            let clock = MagicClock(elapsed: MagicClock.starts[castStage] + castStageAge)
            magic.cast(g, clock, edge: travel, back: back, continuation: true, spacingEdge: bakedEdge)
        } else if clip == "SerpentRay" {
            g.scaleBy(x: 1, y: 0.51)
            magic.beam(g, front: 0, edge: travel, shot: clipAge - 11.05, hold: 4.70, fade: 0.30)
        } else if clip == "ArcanaRhythm" {
            let progress = clamp((clipAge - 2.50) / 0.4, 0, 1)
            let seal = min(170, max(0, travel - 36))
            let reach = min(410, max(0, travel - seal))
            let tip = seal + reach * (1 - pow(1 - progress, 1.45))
            let alpha = smooth(progress / 0.07) * (1 - smooth((progress - 0.59) / 0.41))
            g.setAlpha(alpha)
            g.setFillColor(rose)
            g.fillEllipse(in: centered(NSPoint(x: tip - 53, y: 0), 105, 11))
            g.setFillColor(pearl)
            g.fillEllipse(in: centered(NSPoint(x: tip - 44, y: 0), 88, 4))
        }
    }
}

extension PetWorld {
    static func checkInteractions(panel: NSPanel, assets: URL) throws {
        func expect(_ condition: @autoclosure () -> Bool, _ message: String) throws {
            if !condition() {
                throw NSError(domain: "PetWorldSmoke", code: 1, userInfo: [NSLocalizedDescriptionKey: message])
            }
        }

        func mouse(_ type: NSEvent.EventType, at point: NSPoint, on layer: SceneLayer) throws {
            guard let event = NSEvent.mouseEvent(
                with: type, location: layer.panel.convertPoint(fromScreen: point), modifierFlags: [],
                timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: layer.panel.windowNumber,
                context: nil, eventNumber: 0, clickCount: 1, pressure: type == .leftMouseUp ? 0 : 1
            ) else {
                throw NSError(domain: "PetWorldSmoke", code: 2, userInfo: [NSLocalizedDescriptionKey: "could not make mouse event"])
            }
            switch type {
            case .leftMouseDown: layer.view.mouseDown(with: event)
            case .leftMouseDragged: layer.view.mouseDragged(with: event)
            case .leftMouseUp: layer.view.mouseUp(with: event)
            default: break
            }
        }

        func hasPaint(_ layer: SceneLayer, at point: NSPoint) -> Bool {
            let local = layer.panel.convertPoint(fromScreen: point)
            let rect = centered(local, 48, 48).intersection(layer.view.bounds)
            guard !rect.isEmpty, let bitmap = layer.view.bitmapImageRepForCachingDisplay(in: rect) else { return false }
            layer.view.cacheDisplay(in: rect, to: bitmap)
            for y in stride(from: 0, to: bitmap.pixelsHigh, by: 3) {
                for x in stride(from: 0, to: bitmap.pixelsWide, by: 3) {
                    if let color = bitmap.colorAt(x: x, y: y), color.alphaComponent > 0.12 { return true }
                }
            }
            return false
        }

        func runMenuItem(_ item: NSMenuItem?) -> Bool {
            guard let item = item, item.isEnabled, let action = item.action else { return false }
            return NSApp.sendAction(action, to: item.target, from: item)
        }

        guard let screen = panel.screen ?? NSScreen.main else {
            throw NSError(domain: "PetWorldSmoke", code: 3, userInfo: [NSLocalizedDescriptionKey: "AppKit scene has no screen"])
        }
        let visible = screen.visibleFrame
        let center = NSPoint(x: visible.midX, y: visible.midY)
        let frame = centered(center, 260, 220)
        let owner = NSPanel(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel],
                            backing: .buffered, defer: false)
        owner.isReleasedWhenClosed = false
        owner.isOpaque = false
        owner.backgroundColor = .clear
        owner.hidesOnDeactivate = false
        owner.level = panel.level
        owner.orderFrontRegardless()
        defer { owner.close() }

        let world = PetWorld(panel: owner, assets: assets)
        world.petAnchor = { center }
        world.dimHand = { center + NSPoint(x: 46, y: 26) }
        var events: [(kind: String, value: String)] = []
        world.onAction = { events.append(($0, $1)) }
        try expect(world.hasRequiredArt && owner.isVisible, "independent AppKit scene or its artwork is unavailable")

        for (command, kind, value) in [
            ("bright:1", "collect", "1"), ("focus:1:bright", "collect", "1"),
            ("focus:3:dim", "collect", "3"), ("focus:5:bright", "collect", "5"), ("dim:1", "dimHit", "")
        ] {
            world.handle("stars", "clear")
            world.handle("stars", command)
            for _ in 0..<10 { world.tick(0.12) }
            guard let star = world.stars.first else {
                throw NSError(domain: "PetWorldSmoke", code: 4, userInfo: [NSLocalizedDescriptionKey: "missing star window for \(command)"])
            }
            try expect(star.layer.panel.isVisible && hasPaint(star.layer, at: star.center), "star did not render for \(command)")
            let before = events.count
            try mouse(.leftMouseDown, at: star.center + NSPoint(x: star.radius * 2, y: 0), on: star.layer)
            try expect(events.count == before, "transparent part of star collected \(command)")
            try mouse(.leftMouseDown, at: star.center, on: star.layer)
            try expect(events.count == before + 1 && events.last?.kind == kind && events.last?.value == value,
                       "star did not deliver the expected callback for \(command)")
            try mouse(.leftMouseDown, at: star.center, on: star.layer)
            try expect(events.count == before + 1, "flashing star collected twice for \(command)")
            for _ in 0..<9 { world.tick(0.12) }
            try expect(world.stars.isEmpty && !star.layer.panel.isVisible, "collected star window did not close for \(command)")
        }

        world.handle("ego", "extract")
        guard let ego = world.ego else {
            throw NSError(domain: "PetWorldSmoke", code: 5, userInfo: [NSLocalizedDescriptionKey: "EGO window was not created"])
        }
        try expect(ego.reveal != nil && ego.layer.panel.isVisible, "EGO arrival did not open the staff window")
        for _ in 0..<14 { world.tick(0.12) }
        try expect(ego.reveal == nil && hasPaint(ego.layer, at: ego.center), "EGO arrival did not reveal the artwork")
        try expect(runMenuItem(world.egoMenu()?.items.first), "EGO cast command could not be activated")
        try expect(world.egoClock != nil && events.last?.kind == "audio" && events.last?.value == "EgoLoveHate",
                   "EGO cast did not start its clock and score")
        let pivot = ego.tip

        func aimWand() throws -> CGFloat {
            let before = ego.angle
            let grip = ego.center + rotated(NSPoint(x: ego.size.width * 0.35, y: 0), before)
            let target = pivot + rotated(grip - pivot, .pi / 6)
            try mouse(.leftMouseDown, at: grip, on: ego.layer)
            try mouse(.leftMouseDragged, at: target, on: ego.layer)
            world.tick(0.10)
            try mouse(.leftMouseUp, at: target, on: ego.layer)
            try expect(magnitude(ego.tip - pivot) < 0.01, "aiming moved the EGO cast pivot")
            return abs(ego.angle - before)
        }

        let initialAim = try aimWand()
        try expect(initialAim > 0.03, "EGO grip event did not rotate the wand")
        world.egoClock?.elapsed = 24.5
        world.tick(0)
        var bearing = ego.angle + .pi
        var edge = world.edge(from: pivot, angle: bearing)
        let seal = pivot + rotated(NSPoint(x: 136 * min(1, edge / 555), y: 0), bearing)
        let sealLayer = world.effectFrames.firstIndex(where: { $0.contains(seal) })
        try expect(sealLayer.map { world.effects[$0].panel.isVisible && hasPaint(world.effects[$0], at: seal) } ?? false,
                   "EGO charging seal did not render on its aiming axis")

        world.egoClock?.elapsed = 42
        let fireAim = try aimWand()
        try expect(fireAim > 0.01 && fireAim < initialAim, "EGO firing stage did not increase aiming resistance")
        bearing = ego.angle + .pi
        edge = world.edge(from: pivot, angle: bearing)
        let beam = pivot + rotated(NSPoint(x: edge * 0.87, y: 0), bearing)
        let beamLayer = world.effectFrames.firstIndex(where: { $0.contains(beam) })
        try expect(beamLayer.map {
            let layer = world.effects[$0]
            return layer.panel.isVisible && layer.panel.ignoresMouseEvents && hasPaint(layer, at: beam)
        } ?? false, "EGO beam did not render on its aiming axis in a click-through window")

        try expect(runMenuItem(world.egoMenu()?.items.last), "EGO return command could not be activated")
        try expect(ego.returnAge != nil && world.egoClock == nil && events.last?.kind == "stopAudio",
                   "EGO return did not stop and dismiss the cast")
        for _ in 0..<11 { world.tick(0.12) }
        try expect(world.ego == nil && !ego.layer.panel.isVisible
                   && world.effects.allSatisfy { !$0.panel.isVisible } && events.last?.kind == "egoReturn",
                   "EGO window or beam remained after the return")
    }
}
