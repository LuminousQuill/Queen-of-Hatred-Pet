import AppKit
import AVFoundation

final class PetFeedback {
    var headAnchor: (() -> NSPoint)?
    var moodAnchor: (() -> NSPoint)?
    var hitAnchor: (() -> NSPoint)?
    var audioOffset: ((String) -> TimeInterval)?
    var hitVisualsEnabled = true

    private weak var owner: NSPanel?
    private let bubble: FeedbackBubble
    private let notice: MoodDeltaView
    private let impacts: CorrosionImpactView
    private let bubblePanel: NSPanel
    private let noticePanel: NSPanel
    private let impactPanel: NSPanel
    private let audio: FeedbackAudio
    private var moodQueue: [Int] = []
    private var noticeAge: Double = 0
    private var noticeActive = false
    private var scale: CGFloat = 1
    private var pinned = true
    private var serpent = false
    private var closed = false

    var isBubbleVisible: Bool { bubblePanel.isVisible }
    var isMoodNoticeVisible: Bool { noticePanel.isVisible }
    var hitRecoil: CGFloat { hitVisualsEnabled ? impacts.recoil : 0 }

    init(panel: NSPanel, assets: URL) {
        let bubbleView = FeedbackBubble(frame: .zero)
        let noticeView = MoodDeltaView(frame: .zero)
        let impactView = CorrosionImpactView(frame: .zero)
        bubble = bubbleView
        notice = noticeView
        impacts = impactView
        owner = panel
        audio = FeedbackAudio(directory: assets.appendingPathComponent("audio", isDirectory: true))
        bubblePanel = Self.makePanel(view: bubbleView, title: "本地台词", passThrough: false)
        noticePanel = Self.makePanel(view: noticeView, title: "心情变化", passThrough: true)
        impactPanel = Self.makePanel(view: impactView, title: "受击反馈", passThrough: true)
        bubbleView.dismiss = { [weak self] in _ = self?.dismissBubble() }
    }

    func handle(_ event: String, _ value: String) {
        guard !closed else { return }
        switch event {
        case "bubble":
            if value.isEmpty { _ = dismissBubble() }
            else { bubble.setLine(value); placeBubble() }
        case "mood":
            if let change = Int(value), change != 0 {
                moodQueue.append(change)
                if !noticeActive { nextNotice(); placeNotice() }
            }
        case "hit":
            guard hitVisualsEnabled else { return }
            let anchor = hitAnchor?() ?? NSEvent.mouseLocation
            impacts.append(at: anchor, scale: scale, serpent: serpent, tap: Int(value) ?? 1)
            placeImpacts()
        case "phase":
            serpent = value == "serpent"
            if value != "kneeling" { audio.stopIfCurrent("CorrosionCry") }
        case "audio":
            audio.play(value, offset: audioOffset?(value) ?? 0)
        case "stopAudio":
            audio.stop(value)
        case "chime":
            audio.chime(value)
        case "lifecycle" where value == "quit":
            shutdown()
        default:
            break
        }
    }

    func update(volume: Int, enabled: Bool, pinned: Bool, scale: CGFloat) {
        self.pinned = pinned
        self.scale = max(0.1, scale)
        audio.setVolume(enabled ? Float(max(0, min(100, volume))) / 100 : 0)
        placeBubble()
        placeNotice()
        placeImpacts()
    }

    func tick(_ dt: Double) {
        guard !closed, dt.isFinite && dt >= 0 else { return }
        noticeAge += dt
        while noticeActive && noticeAge >= 1.55 {
            let remaining = noticeAge - 1.55
            nextNotice()
            if noticeActive { noticeAge = remaining }
        }
        impacts.advance(dt)
        placeBubble()
        placeNotice()
        placeImpacts()
        audio.collectFinished()
    }

    @discardableResult func dismissBubble() -> Bool {
        let hadLine = !bubble.line.isEmpty
        bubble.setLine("")
        bubblePanel.orderOut(nil)
        return hadLine
    }

    func shutdown() {
        guard !closed else { return }
        closed = true
        audio.stopAll()
        bubblePanel.orderOut(nil)
        noticePanel.orderOut(nil)
        impactPanel.orderOut(nil)
    }

    deinit {
        bubblePanel.close()
        noticePanel.close()
        impactPanel.close()
    }

    private static func makePanel(view: NSView, title: String, passThrough: Bool) -> NSPanel {
        let rect = NSRect(x: 0, y: 0, width: 32, height: 32)
        let panel = NSPanel(contentRect: rect, styleMask: [.borderless, .nonactivatingPanel],
                            backing: .buffered, defer: true)
        panel.backgroundColor = .clear
        panel.isOpaque = false
        panel.hasShadow = false
        panel.isReleasedWhenClosed = false
        panel.hidesOnDeactivate = false
        panel.ignoresMouseEvents = passThrough
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        panel.title = title
        panel.contentView = view
        return panel
    }

    private func place(_ panel: NSPanel, at rect: NSRect?) {
        guard !closed, let owner = owner, owner.isVisible, let rect = rect else {
            if panel.isVisible { panel.orderOut(nil) }
            return
        }
        let level: NSWindow.Level = pinned ? .floating : .normal
        if panel.level != level { panel.level = level }
        if panel.frame != rect { panel.setFrame(rect, display: false) }
        panel.contentView?.needsDisplay = true
        if !panel.isVisible { panel.orderFrontRegardless() }
    }

    private var face: NSPoint? {
        if let anchor = headAnchor?() { return anchor }
        guard let bounds = owner?.frame else { return nil }
        return NSPoint(x: bounds.midX, y: bounds.maxY - 75 * scale)
    }

    private func workArea(for anchor: NSPoint) -> NSRect? {
        let screen = NSScreen.screens.first { $0.frame.contains(anchor) } ?? owner?.screen ?? NSScreen.main
        return screen?.visibleFrame
    }

    private func placeBubble() {
        guard !bubble.line.isEmpty, let face = face, let work = workArea(for: face) else {
            place(bubblePanel, at: nil)
            return
        }
        let layout = Self.bubbleFrame(
            face: face, size: bubble.preferredSize(maximumWidth: work.width - 8), area: work, scale: scale)
        bubble.tailX = layout.tipX
        bubble.above = layout.above
        place(bubblePanel, at: layout.frame)
    }

    static func bubbleFrame(face: NSPoint, size: NSSize, area: NSRect,
                            scale: CGFloat) -> (frame: NSRect, tipX: CGFloat, above: Bool) {
        let work = area.insetBy(dx: 3, dy: 3)
        let width = min(size.width, work.width)
        let height = min(size.height, work.height)
        let above = face.y + 21 * scale + height <= work.maxY || face.y - height < work.minY
        let preferredY = above ? face.y + 18 * scale : face.y - height - 18 * scale
        let y = bound(preferredY, low: work.minY, high: work.maxY - height)
        let preferredSide: CGFloat = face.x + width + 12 <= work.maxX ? 1 : -1
        let rightSide = preferredSide > 0
        let preferredX = rightSide ? face.x - 12 : face.x - width + 12
        let x = bound(preferredX, low: work.minX, high: work.maxX - width)
        let localTip = bound(face.x - x, low: 9, high: width - 9)
        return (NSRect(x: x, y: y, width: width, height: height).integral, localTip, above)
    }

    private func nextNotice() {
        noticeAge = 0
        noticeActive = !moodQueue.isEmpty
        if noticeActive { notice.delta = moodQueue.removeFirst() }
    }

    private func placeNotice() {
        guard noticeActive, let face = face else {
            place(noticePanel, at: nil)
            return
        }
        let crown = moodAnchor?() ?? NSPoint(x: face.x, y: face.y + 31 * scale)
        guard let work = workArea(for: crown) else { place(noticePanel, at: nil); return }
        let width = 70 * scale
        let height = 31 * scale
        let u = min(1, max(0, noticeAge / 0.46))
        let rise = CGFloat(5 + 7 * u * u * (3 - 2 * u)) * scale
        let x = Self.bound(crown.x - width / 2, low: work.minX, high: work.maxX - width)
        let y = Self.bound(crown.y + rise, low: work.minY, high: work.maxY - height)
        notice.alphaValue = CGFloat(min(1, max(0, (1.55 - noticeAge) / 0.32)))
        place(noticePanel, at: NSRect(x: x, y: y, width: width, height: height).integral)
    }

    private func placeImpacts() {
        let frame = hitVisualsEnabled ? impacts.containingFrame : nil
        if let frame = frame { impacts.origin = frame.origin }
        place(impactPanel, at: frame)
    }

    private static func bound(_ value: CGFloat, low: CGFloat, high: CGFloat) -> CGFloat {
        min(max(low, high), max(low, value))
    }

    static func layoutCheck() -> Bool {
        let work = NSRect(x: -900, y: 40, width: 900, height: 640)
        let size = NSSize(width: 312, height: 81)
        let left = bubbleFrame(face: NSPoint(x: -897, y: 45), size: size, area: work, scale: 1)
        let right = bubbleFrame(face: NSPoint(x: -2, y: 670), size: size, area: work, scale: 1.3)
        return left.above && !right.above && work.contains(left.frame) && work.contains(right.frame) &&
               left.tipX < size.width / 2 && right.tipX > size.width / 2 && FeedbackAudio.chimeCheck()
    }
}

private final class FeedbackBubble: NSView {
    private static let textColor = NSColor(srgbRed: 1, green: 0.96, blue: 0.98, alpha: 1)
    private static let rim = NSColor(srgbRed: 0.89, green: 0.68, blue: 0.77, alpha: 0.9)
    private static let glass = NSGradient(colors: [
        NSColor(srgbRed: 0.39, green: 0.26, blue: 0.35, alpha: 0.84),
        NSColor(srgbRed: 0.24, green: 0.16, blue: 0.24, alpha: 0.81),
        NSColor(srgbRed: 0.18, green: 0.13, blue: 0.20, alpha: 0.75)
    ])

    private(set) var line = ""
    private var displayLine = ""
    private var tracking: NSTrackingArea?
    private var hovered = false
    var tailX: CGFloat = 12
    var above = true
    var dismiss: (() -> Void)?
    override var isOpaque: Bool { false }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    private var attributes: [NSAttributedString.Key: Any] {
        let style = NSMutableParagraphStyle()
        style.alignment = .center
        style.lineBreakMode = .byCharWrapping
        style.minimumLineHeight = 23
        return [.font: NSFont.systemFont(ofSize: 16), .foregroundColor: Self.textColor, .paragraphStyle: style]
    }

    func setLine(_ text: String) {
        line = text
        displayLine = text
        if text.isEmpty { hovered = false }
        setAccessibilityRole(.button)
        setAccessibilityLabel(text.isEmpty ? "本地台词" : "本地台词：\(text)（点按收起）")
        needsDisplay = true
    }

    func preferredSize(maximumWidth: CGFloat) -> NSSize {
        let font = NSFont.systemFont(ofSize: 16)
        let measure: [NSAttributedString.Key: Any] = [.font: font]
        let natural = (line as NSString).size(withAttributes: measure).width
        let wrap: CGFloat = max(28, min(272, maximumWidth - 58))
        let rows = max(1, ceil(natural / wrap))
        var lineWidth = min(wrap, ceil(natural / rows) + font.pointSize)
        displayLine = line
        if rows == 2, let pause = line.firstIndex(where: { "，、！？。；".contains($0) }) {
            let split = line.distance(from: line.startIndex, to: pause)
            if split >= line.count / 3 && split < line.count * 2 / 3 {
                let after = line.index(after: pause)
                let first = String(line[..<after])
                let second = String(line[after...])
                let widest = max((first as NSString).size(withAttributes: measure).width,
                                  (second as NSString).size(withAttributes: measure).width)
                if widest <= wrap {
                    displayLine = first + "\n" + second
                    lineWidth = ceil(widest) + 2
                }
            }
        }
        let width = max(112, min(maximumWidth, lineWidth + 58))
        let bounds = (displayLine as NSString).boundingRect(
            with: NSSize(width: max(28, width - 58), height: 300),
            options: [.usesLineFragmentOrigin, .usesFontLeading], attributes: attributes)
        return NSSize(width: ceil(width), height: ceil(max(23, bounds.height) + 35))
    }

    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        if let tracking = tracking { removeTrackingArea(tracking) }
        let area = NSTrackingArea(rect: .zero, options: [.inVisibleRect, .mouseEnteredAndExited, .activeAlways],
                                 owner: self, userInfo: nil)
        tracking = area
        addTrackingArea(area)
    }

    override func mouseEntered(with event: NSEvent) { hovered = true; needsDisplay = true }
    override func mouseExited(with event: NSEvent) { hovered = false; needsDisplay = true }
    override func mouseDown(with event: NSEvent) {}
    override func mouseUp(with event: NSEvent) { dismiss?() }
    override func accessibilityPerformPress() -> Bool { dismiss?(); return true }

    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill()
        dirtyRect.fill(using: .copy)
        let body = bounds.insetBy(dx: 2, dy: 2).insetBy(dx: 0, dy: 4)
        let outline = NSBezierPath(roundedRect: body, xRadius: 20, yRadius: 20)
        let seam = above ? body.minY : body.maxY
        let tipY: CGFloat = above ? 1 : bounds.maxY - 1
        let shoulder = max(body.minX + 12, min(body.maxX - 12, tailX + (tailX < body.midX ? 12 : -12)))
        let tail = NSBezierPath()
        tail.move(to: NSPoint(x: shoulder - 7, y: seam))
        tail.curve(to: NSPoint(x: tailX, y: tipY),
                   controlPoint1: NSPoint(x: shoulder - 4, y: seam),
                   controlPoint2: NSPoint(x: tailX + 3, y: tipY + (above ? 2 : -2)))
        tail.curve(to: NSPoint(x: shoulder + 7, y: seam),
                   controlPoint1: NSPoint(x: tailX + 5, y: tipY + (above ? 2 : -2)),
                   controlPoint2: NSPoint(x: shoulder + 4, y: seam))
        tail.close()
        NSColor(srgbRed: 0.25, green: 0.17, blue: 0.26, alpha: 0.82).setFill()
        tail.fill()
        if let glass = Self.glass { glass.draw(in: outline, angle: -52) }
        else { outline.fill() }
        Self.rim.setStroke()
        outline.lineWidth = 1.1
        outline.stroke()
        tail.lineWidth = 0.8
        tail.stroke()

        drawHeart(at: NSPoint(x: body.minX + 13, y: body.maxY - 14))
        drawStar(at: NSPoint(x: body.maxX - 13, y: body.minY + 9), radius: 4)
        let textRect = body.insetBy(dx: 27, dy: 11)
        (displayLine as NSString).draw(with: textRect,
            options: [.usesLineFragmentOrigin, .usesFontLeading], attributes: attributes)
        if hovered {
            ("×" as NSString).draw(at: NSPoint(x: body.maxX - 18, y: body.maxY - 19),
                                   withAttributes: [.font: NSFont.systemFont(ofSize: 14), .foregroundColor: Self.textColor])
        }
    }

    private func drawHeart(at point: NSPoint) {
        let heart = NSBezierPath()
        heart.move(to: NSPoint(x: point.x, y: point.y - 5))
        heart.curve(to: NSPoint(x: point.x - 5, y: point.y + 2), controlPoint1: NSPoint(x: point.x - 5, y: point.y - 1),
                    controlPoint2: NSPoint(x: point.x - 6, y: point.y))
        heart.curve(to: NSPoint(x: point.x, y: point.y + 2), controlPoint1: NSPoint(x: point.x - 5, y: point.y + 5),
                    controlPoint2: NSPoint(x: point.x - 1, y: point.y + 5))
        heart.curve(to: NSPoint(x: point.x + 5, y: point.y + 2), controlPoint1: NSPoint(x: point.x + 1, y: point.y + 5),
                    controlPoint2: NSPoint(x: point.x + 5, y: point.y + 5))
        heart.curve(to: NSPoint(x: point.x, y: point.y - 5), controlPoint1: NSPoint(x: point.x + 6, y: point.y),
                    controlPoint2: NSPoint(x: point.x + 5, y: point.y - 1))
        heart.close()
        NSColor(srgbRed: 0.90, green: 0.33, blue: 0.58, alpha: 1).setFill()
        heart.fill()
        Self.rim.setStroke()
        heart.lineWidth = 0.7
        heart.stroke()
        drawStar(at: NSPoint(x: point.x + 6, y: point.y + 3), radius: 2.5)
    }

    private func drawStar(at center: NSPoint, radius: CGFloat) {
        let mark = NSBezierPath()
        for i in 0..<8 {
            let theta = CGFloat(i) * .pi / 4
            let reach = i.isMultiple(of: 2) ? radius : radius * 0.34
            let point = NSPoint(x: center.x + cos(theta) * reach, y: center.y + sin(theta) * reach)
            if i == 0 { mark.move(to: point) } else { mark.line(to: point) }
        }
        mark.close()
        NSColor(srgbRed: 1, green: 0.86, blue: 0.63, alpha: 1).setFill()
        mark.fill()
    }
}

private final class MoodDeltaView: NSView {
    var delta = 1
    override var isOpaque: Bool { false }

    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill()
        dirtyRect.fill(using: .copy)
        let positive = delta > 0
        let tint = positive ? NSColor(srgbRed: 0.63, green: 0.95, blue: 0.62, alpha: 1)
                            : NSColor(srgbRed: 0.96, green: 0.53, blue: 0.52, alpha: 1)
        let s = bounds.height / 31
        let card = NSBezierPath(roundedRect: bounds.insetBy(dx: 1, dy: 1), xRadius: 14 * s, yRadius: 14 * s)
        NSColor(srgbRed: 0.15, green: 0.13, blue: 0.19, alpha: 0.93).setFill()
        card.fill()
        tint.setStroke()
        card.stroke()

        let face = NSBezierPath(ovalIn: NSRect(x: 7 * s, y: 5 * s, width: 21 * s, height: 21 * s))
        face.lineWidth = 1.15 * s
        face.stroke()
        tint.setFill()
        NSBezierPath(ovalIn: NSRect(x: 12 * s, y: 16 * s, width: 3 * s, height: 3 * s)).fill()
        NSBezierPath(ovalIn: NSRect(x: 20 * s, y: 16 * s, width: 3 * s, height: 3 * s)).fill()
        let mouth = NSBezierPath()
        let edge: CGFloat = positive ? 13 : 10.5
        let control: CGFloat = positive ? 7.5 : 16
        mouth.move(to: NSPoint(x: 12.5 * s, y: edge * s))
        mouth.curve(to: NSPoint(x: 22.5 * s, y: edge * s),
                    controlPoint1: NSPoint(x: 15.5 * s, y: control * s),
                    controlPoint2: NSPoint(x: 19.5 * s, y: control * s))
        mouth.lineWidth = 1.4 * s
        mouth.lineCapStyle = .round
        mouth.stroke()
        let sign = positive ? "+" : ""
        ((sign + String(delta)) as NSString).draw(at: NSPoint(x: 33 * s, y: 5 * s), withAttributes: [
            .font: NSFont.monospacedDigitSystemFont(ofSize: 17 * s, weight: .bold), .foregroundColor: tint
        ])
    }
}

private final class CorrosionImpactView: NSView {
    private struct Impact {
        var at: NSPoint
        var age: Double
        var scale: CGFloat
        var serpent: Bool
        var tap: Int
    }
    private let duration = 0.66
    private var strikes: [Impact] = []
    var origin = NSPoint.zero
    override var isOpaque: Bool { false }

    var recoil: CGFloat {
        guard let hit = strikes.last, hit.age < 0.24 else { return 0 }
        let t = CGFloat(hit.age / 0.24)
        let amplitude: CGFloat = hit.serpent ? 6 : 3
        return amplitude * hit.scale * (1 - t) * sin(2 * .pi * t)
    }

    var containingFrame: NSRect? {
        var frame: NSRect?
        for strike in strikes {
            let radius = strike.scale * 58
            let bounds = NSRect(x: strike.at.x - radius, y: strike.at.y - radius,
                                width: 2 * radius, height: 2 * radius)
            frame = frame?.union(bounds) ?? bounds
        }
        return frame?.integral
    }

    func append(at point: NSPoint, scale: CGFloat, serpent: Bool, tap: Int) {
        if strikes.count == 8 { strikes.removeFirst() }
        strikes.append(Impact(at: point, age: 0, scale: scale, serpent: serpent, tap: tap))
    }

    func advance(_ dt: Double) {
        for i in strikes.indices { strikes[i].age += dt }
        strikes.removeAll { $0.age >= duration }
    }

    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill()
        dirtyRect.fill(using: .copy)
        for strike in strikes {
            let u = CGFloat(strike.age / duration)
            let growth = 1 - pow(1 - u, 3)
            let opacity = max(0, 1 - u)
            let s = strike.scale
            let point = NSPoint(x: strike.at.x - origin.x, y: strike.at.y - origin.y)
            let tint = strike.serpent ? NSColor(srgbRed: 0.88, green: 0.77, blue: 1, alpha: opacity)
                                      : NSColor(srgbRed: 1, green: 0.69, blue: 0.87, alpha: opacity)
            let radius = s * (4 + 23 * growth)
            let ring = NSBezierPath(ovalIn: NSRect(x: point.x - radius, y: point.y - radius * 0.75,
                                                  width: radius * 2, height: radius * 1.5))
            tint.withAlphaComponent(opacity * 0.65).setStroke()
            ring.lineWidth = max(0.8, s * 1.4)
            ring.stroke()
            tint.setFill()
            for i in 0..<6 {
                let angle = CGFloat(i) * 2.39996 + CGFloat(strike.tap % 3) * 0.2
                let distance = s * (7 + CGFloat(i % 3) * 7) * growth
                let x = point.x + cos(angle) * distance * 1.5
                let y = point.y + sin(angle) * distance + u * u * 19 * s
                let petals = NSBezierPath(ovalIn: NSRect(x: x - s, y: y - s, width: s * 2, height: s * 3))
                petals.fill()
            }
            let flash = (strike.serpent ? 18 : 9) * s * opacity * opacity
            let flare = NSBezierPath()
            flare.move(to: NSPoint(x: point.x - flash, y: point.y - flash * 0.4))
            flare.line(to: NSPoint(x: point.x + flash, y: point.y + flash * 0.45))
            NSColor.white.withAlphaComponent(opacity * opacity).setStroke()
            flare.lineWidth = 2.2 * s
            flare.lineCapStyle = .round
            flare.stroke()
        }
    }
}

private final class FeedbackAudio {
    private let directory: URL
    private var main: AVAudioPlayer?
    private var mainName = ""
    private var egoCast: AVAudioPlayer?
    private var bell: AVAudioPlayer?
    private var effects: [AVAudioPlayer] = []
    private var volume: Float = 1
    private lazy var greetBell = Self.chimeData(pitch: 659.25)
    private lazy var castBell = Self.chimeData(pitch: 880)
    private static let independentTracks: Set<String> = [
        "MoodStarCollected", "MoodCorrosionHit", "MoodInsightComplete", "CorrosionReveal", "SerpentRecovery"
    ]

    init(directory: URL) { self.directory = directory }

    static func chimeCheck() -> Bool {
        let greet = chimeData(pitch: 659.25)
        let cast = chimeData(pitch: 880)
        return greet.count == 22_094 && cast.count == greet.count &&
               greet.starts(with: "RIFF".utf8) && cast.starts(with: "RIFF".utf8) && greet != cast
    }

    func play(_ track: String, offset: TimeInterval) {
        if track.isEmpty { stopMain(); return }
        let url = directory.appendingPathComponent(track).appendingPathExtension("wav")
        let independent = Self.independentTracks.contains(track)
        let egoTrack = track == "EgoLoveHate"
        if egoTrack { stop(track) }
        else if !independent { stopMain() }
        guard let player = try? AVAudioPlayer(contentsOf: url), player.duration > 0, offset.isFinite else { return }
        player.volume = volume
        if track == "ChargeHold" {
            player.numberOfLoops = -1
            player.currentTime = offset > 0 ? offset.truncatingRemainder(dividingBy: player.duration) : 0
        } else {
            guard offset < player.duration else { return }
            player.currentTime = max(0, offset)
        }
        if egoTrack {
            egoCast = player
        } else if independent {
            collectFinished()
            if effects.count >= 16 { effects.removeFirst().stop() }
            effects.append(player)
        } else {
            main = player
            mainName = track
        }
        player.play()
    }

    func chime(_ action: String) {
        guard action == "Greet" || action == "Cast" else { return }
        bell?.stop()
        bell = try? AVAudioPlayer(data: action == "Cast" ? castBell : greetBell, fileTypeHint: AVFileType.wav.rawValue)
        bell?.volume = volume
        bell?.play()
    }

    func stopIfCurrent(_ name: String) {
        if mainName == name { stopMain() }
    }

    func stop(_ track: String) {
        if track == "EgoLoveHate" {
            egoCast?.stop()
            egoCast = nil
        } else {
            stopIfCurrent(track)
        }
    }

    func setVolume(_ level: Float) {
        volume = level
        main?.volume = level
        bell?.volume = level
        egoCast?.volume = level
        for player in effects { player.volume = level }
    }

    func collectFinished() {
        effects.removeAll { !$0.isPlaying }
        if let egoCast = egoCast, !egoCast.isPlaying { self.egoCast = nil }
    }

    func stopAll() {
        stopMain()
        stop("EgoLoveHate")
        bell?.stop()
        bell = nil
        for player in effects { player.stop() }
        effects.removeAll()
    }

    private func stopMain() {
        main?.stop()
        main = nil
        mainName = ""
    }

    private static func chimeData(pitch: Double) -> Data {
        let rate: UInt32 = 22_050
        let count: UInt32 = 11_025
        var data = Data()
        func append<T: FixedWidthInteger>(_ value: T) {
            var littleEndian = value.littleEndian
            Swift.withUnsafeBytes(of: &littleEndian) { data.append(contentsOf: $0) }
        }
        data.append(contentsOf: "RIFF".utf8)
        append(UInt32(36) + count * 2)
        data.append(contentsOf: "WAVEfmt ".utf8)
        append(UInt32(16))
        append(UInt16(1))
        append(UInt16(1))
        append(rate)
        append(rate * 2)
        append(UInt16(2))
        append(UInt16(16))
        data.append(contentsOf: "data".utf8)
        append(count * 2)
        func note(_ t: Double, _ frequency: Double) -> Double {
            guard t > 0 else { return 0 }
            return sin(2 * .pi * frequency * t) * min(1, t * 200) * exp(-11 * t)
        }
        for i in 0..<count {
            let time = Double(i) / Double(rate)
            let sample = note(time, pitch) + 0.7 * note(time - 0.085, pitch * 1.5)
            append(Int16(sample * 8_500 * min(1, Double(count - i) / 220)))
        }
        return data
    }
}
