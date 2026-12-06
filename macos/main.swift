import AppKit
import AVFoundation

private final class PetPanel: NSPanel {
    override var canBecomeKey: Bool { true }
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }
}
private final class PetCanvas: NSView {
    weak var host: PetApp?
    var body: SpriteFrame?
    var chart: SpriteFrame?
    var sign: CGFloat = 1
    var recoil: CGFloat = 0
    private var down: NSPoint?
    private var origin = NSPoint.zero
    private var dragged = false
    private var crossed = false
    var capturing: Bool { down != nil }
    override var isOpaque: Bool { false }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    func canvasPoint(_ source: NSPoint) -> NSPoint {
        NSPoint(x: bounds.midX + (source.x-167)*sign + recoil, y: 358-source.y)
    }
    func sourcePoint(_ local: NSPoint) -> NSPoint {
        NSPoint(x: (local.x-bounds.midX-recoil)*sign+167, y: 358-local.y)
    }
    func screenPoint(_ source: NSPoint) -> NSPoint {
        window?.convertPoint(toScreen: convert(canvasPoint(source), to: nil)) ?? .zero
    }
    func hit(_ global: NSPoint) -> Bool {
        guard let w = window, w.frame.contains(global) else { return false }
        return body?.covers(sourcePoint(convert(w.convertPoint(fromScreen: global), from: nil))) ?? false
    }
    override func draw(_ dirtyRect: NSRect) {
        guard let g = NSGraphicsContext.current?.cgContext else { return }
        g.clear(dirtyRect)
        g.saveGState()
        g.translateBy(x: bounds.midX+recoil, y: 0)
        g.scaleBy(x: sign, y: 1)
        let box = CGRect(x: -167, y: 0, width: 465, height: 358)
        if let frame = body { g.draw(frame.image, in: box) }
        if let frame = chart { g.draw(frame.image, in: box) }
        g.restoreGState()
    }
    override func mouseDown(with event: NSEvent) {
        guard let h = host, let w = window, !h.state.departing else { return }
        down = NSEvent.mouseLocation; origin = w.frame.origin; dragged = false; crossed = false
        h.state.pointerBusy = true
        w.makeKey()
    }
    override func mouseDragged(with event: NSEvent) {
        guard let h = host, let start = down else { return }
        let pos = NSEvent.mouseLocation, dx = pos.x-start.x, dy = pos.y-start.y
        if !crossed && hypot(dx,dy) >= 4 {
            crossed = true
            if h.state.request("Drag") { dragged = true; h.world.beginPetDrag() }
        }
        if dragged { h.world.movePetDrag(to: NSPoint(x: origin.x+dx, y: origin.y+dy)) }
    }
    override func mouseUp(with event: NSEvent) {
        guard down != nil, let h = host else { return }
        down = nil; h.state.pointerBusy = false
        if dragged { h.world.endPetDrag(); _ = h.state.request("drop") }
        else if !crossed { h.state.tapPet() }
        dragged = false
    }
    override func rightMouseUp(with event: NSEvent) { host?.orders.open(near: NSEvent.mouseLocation) }
}

private final class PetApp: NSObject, NSApplicationDelegate {
    let state: PetState
    let smoke: Bool
    let panel = PetPanel(contentRect: .zero,styleMask: [.borderless],backing: .buffered,defer: false)
    let canvas = PetCanvas()
    let library: Motions
    let assets: URL
    lazy var world = PetWorld(panel: panel, assets: assets)
    lazy var feedback = PetFeedback(panel: panel, assets: assets)
    lazy var orders = Orders(state)
    private var keyMonitor: Any?
    private var timer: Timer?
    private var lastTime = 0.0
    private var direction: CGFloat = 1
    private var face = "", faceAge = 0.0
    private var currentKey = "", currentAge = 0.0
    private var quitting = false, pendingQuit = false
    private var storedOrigin = NSPoint.zero, nextSave = 2.0
    private var pose: Pose? { library.poses[currentKey] }

    init(assets: URL, state: PetState, smoke: Bool) throws {
        self.assets = assets; self.state = state; self.smoke = smoke
        library = try Motions(assets.appendingPathComponent("motions"))
        super.init()
    }
    func applicationDidFinishLaunching(_ notification: Notification) {
        panel.isOpaque = false; panel.backgroundColor = .clear; panel.hasShadow = false
        panel.isReleasedWhenClosed = false; panel.hidesOnDeactivate = false
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        panel.contentView = canvas; canvas.host = self
        let visible = NSScreen.main?.visibleFrame ?? NSRect(x: 0,y: 0,width: 1280,height: 800)
        let saved = NSPoint(x: state.defaults.double(forKey: "PetX"), y: state.defaults.double(forKey: "PetY"))
        let hasSavedAnchor = state.defaults.object(forKey: "PetX") != nil && NSScreen.screens.contains { $0.frame.insetBy(dx: -3, dy: -3).contains(saved) }
        let size = CGFloat(state.scale)
        let foot = hasSavedAnchor ? saved : NSPoint(x: visible.minX + visible.width*0.65, y: visible.minY)
        state.grounded = NSScreen.screens.contains { abs($0.visibleFrame.minY-foot.y)<3 && foot.x >= $0.frame.minX && foot.x <= $0.frame.maxX }
        panel.setFrame(NSRect(x: foot.x-315*size,y: foot.y-24*size,width: 630*size,height: 358*size),display:false)
        canvas.bounds = NSRect(x: 0,y: 0,width: 630,height: 358)
        world.motionPoint = { [weak self] p in self?.canvas.screenPoint(p) ?? .zero }
        world.motionCanvas = { [weak self] in
            guard let c = self?.canvas else { return .zero }
            let a = c.screenPoint(.zero), b = c.screenPoint(NSPoint(x:465,y:358))
            return NSRect(x:min(a.x,b.x), y:min(a.y,b.y), width:abs(b.x-a.x), height:abs(b.y-a.y))
        }
        world.petFootOffset = { [weak self] in 24 * CGFloat(self?.state.scale ?? 1) }
        world.petAnchor = { [weak self] in self?.canvas.screenPoint(NSPoint(x:167,y:170)) ?? .zero }
        world.castOrigin = { [weak self] in self?.pose?.castOrigin.map { self?.canvas.screenPoint($0.point) ?? .zero } }
        world.shotOrigin = { [weak self] in self?.pose?.shotOrigin.map { self?.canvas.screenPoint($0.point) ?? .zero } }
        world.dimHand = { [weak self] in
            guard let h = self, let p = h.pose, let hand = h.library.hand(p,age:h.currentAge) else { return nil }
            return h.canvas.screenPoint(hand)
        }
        world.wandPose = { [weak self] in
            guard let h = self, let p = h.pose, let w = h.library.wand(p,age:h.currentAge) else { return nil }
            return (h.canvas.screenPoint(NSPoint(x:w.x,y:w.y)),-w.angle * .pi / 180 * h.canvas.sign,w.opacity)
        }
        feedback.headAnchor = { [weak self] in self?.headAnchor() ?? .zero }
        feedback.hitAnchor = { NSEvent.mouseLocation }
        feedback.audioOffset = { [weak self] cue in
            guard let s = self?.state else { return 0 }
            return (cue == "CorrosionCry" || cue == "SerpentRecovery") ? s.phaseAge : 0
        }
        orders.changed = { [weak self] in self?.syncOptions() }
        orders.quit = { [weak self] in _ = self?.state.request("depart") }
        state.onEvent = { [weak self] in self?.event($0,$1) }
        world.onAction = { [weak self] in self?.action($0,$1) }
        syncOptions()
        world.handle("phase",state.phase.rawValue); feedback.handle("phase",state.phase.rawValue)
        world.handle("grounded",String(state.grounded)); world.handle("clip",state.clip); world.handle("mood",String(state.mood)); world.handle("pressure",String(state.pressure))
        if !state.grounded && state.clip == "Idle" { _ = state.request("idle") }
        _ = state.request("arrival")
        render()
        panel.orderFrontRegardless()
        keyMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] e in
            guard let h = self else { return e }
            if e.keyCode == 53 {
                if h.orders.opened { h.orders.close(); return nil }
                if h.feedback.dismissBubble() || h.state.request("escape") { return nil }
            }
            if let code = e.charactersIgnoringModifiers?.unicodeScalars.first?.value, (0xf704...0xf70f).contains(code),
               h.state.requestKey(Int(code-0xf703),shift:e.modifierFlags.contains(.shift),control:e.modifierFlags.contains(.control),
                                  option:e.modifierFlags.contains(.option),repeated:e.isARepeat) { return nil }
            return e
        }
        lastTime = ProcessInfo.processInfo.systemUptime
        if smoke {
            DispatchQueue.main.async { [self] in
                do { try verify(); print("macOS ordinary edition bundle and AppKit scene OK"); exit(0) }
                catch { fputs("macOS check failed: \(error)\n",stderr); exit(1) }
            }
        } else {
            let t = Timer(timeInterval:1/30.0,repeats:true) { [weak self] _ in
                guard let h = self else { return }
                let now = ProcessInfo.processInfo.systemUptime
                let dt = max(0,now-h.lastTime); h.lastTime = now; h.tick(dt)
            }
            t.tolerance = 0.004; timer = t; RunLoop.main.add(t,forMode:.common)
        }
    }
    func headAnchor() -> NSPoint {
        if let pose = pose, let sample = library.wand(pose,age:currentAge) {
            return canvas.screenPoint(NSPoint(x:sample.headX,y:sample.headY))
        }
        let p: NSPoint
        switch state.phase {
        case .serpent: p = NSPoint(x:236,y:157)
        case .kneeling,.transforming,.recovering: p = NSPoint(x:199,y:238)
        default: p = NSPoint(x:168,y:93)
        }
        return canvas.screenPoint(p)
    }
    func syncOptions() {
        let scale = CGFloat(state.scale), f = panel.frame
        if abs(f.width - 630*scale) > 0.01 {
            panel.setFrame(NSRect(x:f.midX-315*scale,y:f.minY+24*f.width/630-24*scale,width:630*scale,height:358*scale),display:true)
            canvas.bounds = NSRect(x:0,y:0,width:630,height:358)
        }
        panel.level = state.pinned ? .floating : .normal
        feedback.update(volume:state.volume,enabled:state.soundEnabled,pinned:state.pinned,scale:scale)
        world.handle("size",String(state.size)); world.handle("autoMove",String(state.autoMove)); world.handle("pinned",String(state.pinned))
    }
    func event(_ name: String, _ value: String) {
        feedback.handle(name,value)
        switch name {
        case "face": face = "Face"+value; faceAge = 0
        case "clip": face = ""; world.handle(name,value)
        case "mood": world.handle("mood",String(state.mood))
        case "focus": world.handle("focus",String(state.focusRunning))
        case "pressure": world.handle("pressure",String(state.pressure))
        case "lifecycle" where value == "quit":
            quitting = true; timer?.invalidate(); savePosition()
            if pendingQuit { NSApp.reply(toApplicationShouldTerminate:true) } else { NSApp.terminate(nil) }
        default: world.handle(name,value)
        }
    }
    func action(_ name: String, _ value: String) {
        switch name {
        case "collect": if let n = Int(value) { state.collectStar(n) }
        case "dimHit": state.collectStar(2)
        case "clip": _ = state.setMovementClip(value)
        case "facing": direction = value == "-1" ? -1 : 1
        case "grounded": state.grounded = value == "true"
        case "wandHeld": state.wandHeld = value == "true"
        case "wandLeading": state.wandLeading = value == "true"
        case "wandClick": if orders.opened { orders.close() }; state.tapPet()
        case "egoReturn": state.returnEgo()
        case "panel": if value == "open" { orders.open(near:NSEvent.mouseLocation) } else { orders.close() }
        case "audio","stopAudio","chime": feedback.handle(name,value)
        default: break
        }
    }
    func render() {
        let key: String, age: Double, loop: Bool
        if !face.isEmpty {
            key = face; age = faceAge; loop = false
        } else if state.clip == "LoveHate", let stage = state.castStage {
            key = "LoveHate"+stage.rawValue; age = state.castStageAge; loop = false
        } else {
            key = library.key(state.clip,air:!state.grounded,poor:state.poor)
            age = state.phase == .recovering || state.phase == .transforming ? state.phaseAge : state.clipAge
            loop = !["Transforming","Recovering","Arrival","Departure","ArcanaRhythm","LoveShot","ScatterStars","Turn","TurnAir","DimStarSurprise","InsightSalute"].contains(state.clip)
        }
        currentKey = key
        if let p = library.poses[key] { currentAge = loop ? age.truncatingRemainder(dividingBy:p.duration) : min(p.duration,age) }
        let body = library.frame(key,at:age,loop:loop)
        let chart = state.focusRunning && state.clip == "InsightCharge" ? library.frame("InsightChart",at:Double(state.focusDuration)-state.focusRemaining,loop:true) : nil
        let sign = ["Turn","TurnAir"].contains(state.clip) ? -direction : direction
        let recoil = feedback.hitRecoil / CGFloat(state.scale)
        if canvas.body !== body || canvas.chart !== chart || sign != canvas.sign || recoil != canvas.recoil {
            canvas.body = body; canvas.chart = chart; canvas.sign = sign; canvas.recoil = recoil; canvas.needsDisplay = true
        }
    }
    func tick(_ dt: Double) {
        faceAge += dt; if faceAge >= 1.65 { face = "" }
        state.tick(dt); render()
        world.handle("panel",String(orders.opened))
        world.handle("busy",String(state.busy))
        world.tick(dt)
        world.handle("clipAge",String(state.clipAge)); world.handle("castStageAge",String(state.castStageAge))
        feedback.tick(dt); orders.tick()
        let passThrough = !canvas.capturing && !canvas.hit(NSEvent.mouseLocation)
        if panel.ignoresMouseEvents != passThrough { panel.ignoresMouseEvents = passThrough }
        nextSave -= dt; if nextSave <= 0 { savePosition(); nextSave = 2 }
    }
    func savePosition() {
        let p = canvas.screenPoint(NSPoint(x:167,y:334))
        if p != storedOrigin && !canvas.capturing {
            storedOrigin = p; state.defaults.set(Double(p.x),forKey:"PetX"); state.defaults.set(Double(p.y),forKey:"PetY")
        }
    }
    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        if quitting { return .terminateNow }
        pendingQuit = true; _ = state.request("depart"); return .terminateLater
    }
    func applicationWillTerminate(_ notification: Notification) {
        if let m = keyMonitor { NSEvent.removeMonitor(m) }
        savePosition(); state.save(); feedback.shutdown()
    }
    private func verify() throws {
        func check(_ ok: Bool, _ message: String) throws {
            if !ok { throw NSError(domain:"QueenPet",code:1,userInfo:[NSLocalizedDescriptionKey:message]) }
        }
        try runStateChecks()
        try PetWorld.checkInteractions(panel:panel,assets:assets)
        try check(world.hasRequiredArt && PetFeedback.layoutCheck(),"Wand, EGO seal art, bubble geometry or chime")
        for (k,p) in library.poses {
            try autoreleasepool {
                guard let f = library.frame(k,at:p.duration*0.42,loop:false) else {
                    try check(false,"Cannot decode WebP "+k); return
                }
                try check(f.image.width == 465 && f.image.height == 358,"Frame geometry "+k)
                #if CATALINA
                // Exercise delta composition and rewind using the bundled reader.
                for age in [p.duration, 0.0, p.duration * 0.25] {
                    try check(library.frame(k, at: age, loop: false) != nil, "WebP seek "+k)
                }
                #endif
            }
        }
        for k in ["InsightChart","QuietTouch","Recovering","Transforming","LoveHateFire","LoveHateCatchBreath","SerpentRay"] {
            try check(library.poses[k] != nil,"Missing "+k)
        }
        let content = try FileManager.default.contentsOfDirectory(at:assets.appendingPathComponent("audio"),includingPropertiesForKeys:nil)
        try check(content.filter{$0.pathExtension == "wav"}.count >= 23,"Sound library")
        for track in content where track.pathExtension == "wav" {
            let player = try AVAudioPlayer(contentsOf: track)
            try check(player.duration > 0, "Cannot load "+track.lastPathComponent)
        }
        print("Checked \(library.poses.count) animations and \(content.count) sound files")
        for _ in 0..<110 { tick(0.04) }
        try check(state.clip == "Idle" && canvas.hit(canvas.screenPoint(NSPoint(x:167,y:170))) && !canvas.hit(canvas.screenPoint(.zero)),"Arrival, alpha hit testing or geometry")
        orders.open(near:headAnchor()); try check(orders.opened && state.panelOpen,"Orders window"); orders.close()
        state.tapPet(); tick(0.3); try check(state.clip == "BlowKiss","Normal click")
        _ = state.request("ArcanaRhythm"); state.tapPet()
        try check(state.longPerformance && !state.request("Drag"),"Protected cast")
        feedback.handle("bubble","以爱的名义！"); feedback.handle("mood","+1"); feedback.tick(0.02)
        try check(feedback.isBubbleVisible && feedback.isMoodNoticeVisible,"Floating bubble and mood notice")
        feedback.shutdown()
    }
}

let application = NSApplication.shared
application.setActivationPolicy(.accessory)
let testMode = CommandLine.arguments.contains("--smoke-test")
let suite = "QueenPet.BundleCheck."+UUID().uuidString
let prefs = testMode ? UserDefaults(suiteName:suite)! : .standard
do {
    guard let assets = Bundle.main.resourceURL else { throw CocoaError(.fileNoSuchFile) }
    let host = try PetApp(assets:assets,state:PetState(defaults:prefs),smoke:testMode)
    application.delegate = host
    withExtendedLifetime(host) { application.run() }
} catch {
    fputs("QueenPet: \(error)\n",stderr); exit(1)
}
