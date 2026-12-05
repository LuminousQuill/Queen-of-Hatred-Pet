import AppKit
import ServiceManagement

private final class OrderButton: NSButton {
    var clicked: () -> Void = {}
    @objc func dispatchClick() { clicked() }
    convenience init(_ title: String, _ block: @escaping () -> Void) {
        self.init(frame: .zero)
        self.title = title
        bezelStyle = .rounded
        target = self
        action = #selector(dispatchClick)
        clicked = block
        setAccessibilityLabel(title)
    }
}

final class Orders: NSObject, NSWindowDelegate {
    private let state: PetState
    private let panel = NSPanel(contentRect: NSRect(x: 0, y: 0, width: 345, height: 330),
                                styleMask: [.titled, .closable, .utilityWindow], backing: .buffered, defer: false)
    private var page = ""
    private var content = NSStackView()
    private var refreshLive: (() -> Void)?
    private var lastAvailability = ""
    var changed: (() -> Void)?
    var opened: Bool { panel.isVisible }
    var quit: (() -> Void)?

    init(_ state: PetState) {
        self.state = state
        super.init()
        panel.isReleasedWhenClosed = false
        panel.hidesOnDeactivate = false
        panel.appearance = NSAppearance(named: .darkAqua)
        panel.delegate = self
        panel.collectionBehavior = [.moveToActiveSpace, .fullScreenAuxiliary]
    }
    func windowWillClose(_ notification: Notification) { state.panelOpen = false }
    func close() { panel.close() }
    func open(near point: NSPoint) {
        state.panelOpen = true
        show("工作指令")
        panel.level = state.pinned ? .floating : .normal
        let area = NSScreen.screens.first { $0.frame.contains(point) }?.visibleFrame ?? NSScreen.main!.visibleFrame
        let size = panel.frame.size
        panel.setFrameOrigin(NSPoint(x: max(area.minX, min(point.x, area.maxX-size.width)),
                                     y: max(area.minY, min(point.y-size.height, area.maxY-size.height))))
        NSApp.activate(ignoringOtherApps: true)
        panel.makeKeyAndOrderFront(nil)
    }
    private var availability: String { "\(state.phase.rawValue)-\(state.focusRunning)-\(state.pressure)-\(state.canExtractEgo)" }
    func tick() {
        guard opened else { return }
        if availability != lastAvailability {
            if state.ordersLocked && (page == "沟通" || page == "洞察" || (page == "压迫" && !state.canPressure)) { show("工作指令") }
            else { show(page) }
        }
        refreshLive?()
    }
    private func label(_ text: String, _ size: CGFloat = 13, _ color: NSColor = .labelColor) -> NSTextField {
        let v = NSTextField(wrappingLabelWithString: text)
        v.font = .systemFont(ofSize: size)
        v.textColor = color
        return v
    }
    private func row(_ views: [NSView]) {
        let line = NSStackView(views: views)
        line.alignment = .centerY
        line.spacing = 9
        content.addArrangedSubview(line)
    }
    private func button(_ title: String, enabled: Bool = true, _ fn: @escaping () -> Void) {
        let b = OrderButton(title, fn)
        b.isEnabled = enabled
        content.addArrangedSubview(b)
    }
    private func show(_ name: String) {
        page = name
        lastAvailability = availability
        refreshLive = nil
        panel.title = name
        let base = NSView()
        panel.contentView = base
        content = NSStackView()
        content.orientation = .vertical
        content.alignment = .leading
        content.spacing = 9
        base.addSubview(content)
        content.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([content.leadingAnchor.constraint(equalTo: base.leadingAnchor, constant: 18),
                                      content.trailingAnchor.constraint(lessThanOrEqualTo: base.trailingAnchor, constant: -12),
                                      content.topAnchor.constraint(equalTo: base.topAnchor, constant: 13)])
        let title = label(name, 21)
        title.font = .boldSystemFont(ofSize: 21)
        if name == "工作指令" { content.addArrangedSubview(title) }
        else { row([OrderButton("‹ 返回") { [weak self] in self?.show("工作指令") },title]) }

        switch name {
        case "工作指令":
            for key in ["本能","洞察","沟通","压迫"] {
                let available = key == "本能" || (!state.ordersLocked || (key == "压迫" && state.canPressure))
                button(key, enabled: available) { [weak self] in self?.show(key) }
            }
        case "本能": settings()
        case "洞察": insight()
        case "沟通":
            let note = label("", 12, .systemPink)
            for (title, key) in [("请求表演星星魔法","magic"),("请求表演阿卡纳律动！！","rhythm"),("请求表演阿卡纳光破斩！！！","lightSlash")] {
                button(title) { [weak self] in
                    guard let self = self else { return }
                    if self.state.request(key) || self.state.clip.contains("Refus") { self.close() }
                    else { note.stringValue = self.state.lastRefusal }
                }
            }
            content.addArrangedSubview(note)
        case "压迫":
            let status = label("",17)
            content.addArrangedSubview(status)
            content.addArrangedSubview(label("压迫会抑制异想体的行为。"))
            refreshLive = { [weak self] in
                guard let s = self?.state else { return }
                status.stringValue = s.pressure ? "压迫进行中　\(Self.clock(s.pressureElapsed))" : "尚未开始压迫"
            }
            button(state.pressure ? "取消压迫" : "开始压迫", enabled: state.canPressure) { [weak self] in
                guard let self = self else { return }
                self.state.setPressure(!self.state.pressure)
                self.show("压迫")
            }
        default: break
        }
        refreshLive?()
    }
    private func settings() {
        let toggles: [(String, ReferenceWritableKeyPath<PetState, Bool>)] = [
            ("互动音效",\.soundEnabled), ("始终置顶",\.pinned), ("自行移动",\.autoMove)]
        for (title,key) in toggles {
            let b = OrderButton(state[keyPath:key] ? "开启" : "关闭") { [weak self] in
                guard let self = self else { return }
                self.state[keyPath:key].toggle()
                self.changed?()
                self.show("本能")
            }
            row([label(title),b])
        }
        let slider = NSSlider(value: Double(state.volume), minValue: 0, maxValue: 100,
                              target: self, action: #selector(volumeChanged(_:)))
        let value = label("\(state.volume)%")
        row([label("音效音量"),slider,value])
        refreshLive = { [weak self] in if let s = self?.state { value.stringValue = "\(s.volume)%" } }
        let note = label("",11,.systemOrange)
        row([label("开机启动"), OrderButton(loginEnabled ? "开启" : "关闭") { [weak self] in
            guard let self = self else { return }
            do { try self.setLogin(!self.loginEnabled); self.show("本能") }
            catch { note.stringValue = error.localizedDescription }
        }])
        var sizes: [NSView] = [label("桌宠大小")]
        for (id,title) in ["小","中","大"].enumerated() {
            let b = OrderButton(title) { [weak self] in
                self?.state.size = id
                self?.changed?()
                self?.show("本能")
            }
            b.state = state.size == id ? .on : .off
            sizes.append(b)
        }
        row(sizes)
        button("退出桌宠") { [weak self] in self?.close(); self?.quit?() }
        content.addArrangedSubview(note)
    }
    @objc private func volumeChanged(_ sender: NSSlider) {
        state.volume = sender.integerValue
        changed?()
        refreshLive?()
    }
    private var loginFile: URL {
        FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Library/LaunchAgents/io.github.LuminousQuill.QueenOfHatredPet.plist")
    }
    private var loginEnabled: Bool {
        if #available(macOS 13.0, *) {
            let status = SMAppService.mainApp.status
            return status == .enabled || status == .requiresApproval
        }
        return FileManager.default.fileExists(atPath: loginFile.path)
    }
    private func setLogin(_ enable: Bool) throws {
        if #available(macOS 13.0, *) {
            if enable {
                try SMAppService.mainApp.register()
                if SMAppService.mainApp.status == .requiresApproval { SMAppService.openSystemSettingsLoginItems() }
            } else { try SMAppService.mainApp.unregister() }
        } else if enable, let exe = Bundle.main.executableURL {
            try FileManager.default.createDirectory(at: loginFile.deletingLastPathComponent(), withIntermediateDirectories: true)
            let prefs: [String:Any] = ["Label":"io.github.LuminousQuill.QueenOfHatredPet","ProgramArguments":[exe.path],"RunAtLoad":true]
            try PropertyListSerialization.data(fromPropertyList:prefs,format:.xml,options:0).write(to:loginFile,options:.atomic)
        } else if loginEnabled { try FileManager.default.removeItem(at:loginFile) }
    }
    static func clock(_ elapsed: Double) -> String {
        let t = max(0,Int(elapsed))
        return String(format:"%02d:%02d:%02d",t/3600,t/60%60,t%60)
    }
    private func insight() {
        let balance = label("",15)
        content.addArrangedSubview(balance)
        let timer = label("",20)
        if state.focusRunning {
            content.addArrangedSubview(timer)
            button("取消本次洞察") { [weak self] in self?.state.cancelFocus(); self?.show("洞察") }
        } else {
            let m = NSTextField(string:"\(state.focusDuration / 60)")
            let s = NSTextField(string:"\(state.focusDuration % 60)")
            m.widthAnchor.constraint(equalToConstant: 48).isActive = true
            s.widthAnchor.constraint(equalToConstant: 40).isActive = true
            row([m,label("分"),s,label("秒")])
            row([5,15,25].map { n in OrderButton("\(n) 分钟") { m.stringValue = "\(n)"; s.stringValue = "0" } })
            button("开始洞察") { [weak self] in
                guard let self = self else { return }
                guard let minutes = Int(m.stringValue), let seconds = Int(s.stringValue),
                      (0...999).contains(minutes), (0...59).contains(seconds), minutes+seconds>0 else {
                    timer.stringValue = "请输入有效的分钟和秒数"; return
                }
                self.state.startFocus(minutes*60+seconds); self.show("洞察")
            }
            content.addArrangedSubview(timer)
        }
        content.addArrangedSubview(label("计时结束后，憎恶女王会创造一颗星星",12,.secondaryLabelColor))
        button("提取E.G.O",enabled:state.canExtractEgo) { [weak self] in
            if self?.state.extractEgo() == true { self?.close() }
        }
        refreshLive = { [weak self] in
            guard let s = self?.state else { return }
            let grade = s.good ? "优" : (s.poor ? "差" : "良")
            balance.stringValue = "心情 \(grade)　\(s.mood)/22　　PE-BOX　\(s.peAvailable)"
            if s.focusRunning { timer.stringValue = Self.clock(ceil(s.focusRemaining)) }
        }
    }
}

