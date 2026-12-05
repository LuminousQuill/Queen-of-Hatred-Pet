import Foundation

enum PetPhase: String {
    case human, kneeling, transforming, serpent, recovering
}

enum PetCastStage: String, CaseIterable {
    case chant = "Chant"
    case chargeOne = "ChargeOne"
    case chargeTwo = "ChargeTwo"
    case chargeThree = "ChargeThree"
    case heartPose = "HeartPose"
    case fire = "Fire"
    case catchBreath = "CatchBreath"

    var duration: Double {
        switch self {
        case .chant: return 3.20
        case .chargeOne: return 8.90
        case .chargeTwo: return 10.40
        case .chargeThree: return 12.10
        case .heartPose: return 3.80
        case .fire: return 8.40
        case .catchBreath: return 10
        }
    }
}

final class PetState {
    static let maxMood = 22
    static let egoCost = 70
    static let scales: [Double] = [0.75, 1, 1.30]
    static let rescueSeconds: Double = 20
    static let transformSeconds: Double = 2.85
    static let recoverySeconds: Double = 15.92
    private static let epsilon = 0.000_001

    let defaults: UserDefaults
    private let random: () -> Double
    var onEvent: ((String, String) -> Void)?

    var pinned: Bool { didSet { defaults.set(pinned, forKey: "Pinned") } }
    var autoMove: Bool {
        didSet {
            defaults.set(autoMove, forKey: "AutoMove")
            if !autoMove && ["Walk", "Fly", "Turn", "TurnAir", "SerpentWalk", "SerpentFly"].contains(clip) { interruptAutomatic() }
        }
    }
    var soundEnabled: Bool { didSet { defaults.set(soundEnabled, forKey: "Sound") } }
    var volume: Int { didSet { defaults.set(volume, forKey: "Volume") } }
    var size: Int { didSet { defaults.set(size, forKey: "Size") } }

    var grounded = true
    var panelOpen = false { didSet { if panelOpen { interruptAutomatic() } } }
    var pointerBusy = false { didSet { if pointerBusy { interruptAutomatic() } } }
    var wandHeld = false { didSet { if wandHeld { interruptAutomatic() } } }
    var wandLeading = false
    private(set) var mood = 15
    private(set) var phase: PetPhase = .human
    private(set) var phaseAge: Double = 0
    private(set) var rescueTaps = 0
    private(set) var pressure = false
    private(set) var pressureElapsed: Double = 0
    private(set) var focusRemaining: Double = 0
    private(set) var focusDuration = 25 * 60
    private(set) var peEarned = 0
    private(set) var egoUnlocked = false
    private(set) var egoOut = false
    private(set) var clip = "Idle"
    private(set) var clipAge: Double = 0
    private(set) var castStage: PetCastStage?
    private(set) var castStageAge: Double = 0
    private(set) var lastRefusal = ""
    private(set) var departing = false

    var poor: Bool { mood < 10 }
    var good: Bool { mood >= 16 }
    var peAvailable: Int { peEarned - (egoUnlocked ? Self.egoCost : 0) }
    var canExtractEgo: Bool { !egoOut && (egoUnlocked || peAvailable >= Self.egoCost) }
    var canPressure: Bool { phase == .human || phase == .kneeling || phase == .serpent }
    var ordersLocked: Bool { phase != .human && phase != .kneeling }
    var longPerformance: Bool { castStage != nil || clip == "ArcanaRhythm" }
    var busy: Bool { clip != baseClip && !automatic }
    var focusRunning: Bool { focusRemaining > 0 }
    var scale: Double { Self.scales[max(0, min(size, Self.scales.count - 1))] }
    private var baseClip: String {
        if phase == .serpent { return grounded ? "SerpentIdle" : "SerpentHover" }
        return grounded ? "Idle" : "Hover"
    }

    private var moodProgress: Double = 0
    private var elapsed: Double = 0
    private var idleDue: Double = 0
    private var openingPending = true
    private var magicIn: Double = 0
    private var actionIn: Double = 13
    private var travelIn: Double = 2
    private var rayIn: Double = 0
    private var saveIn: Double = 1
    private var bubbleUntil: Double = 0
    private var lastLine = ""
    private var voiceBeat = -1
    private var automatic = false
    private var castTimed = false
    private var castHoldAudio = false
    private var alternatesJustice = false
    private var focusSalutePending = false
    private var pendingMoodClip: String?
    private var dimOffered = false
    private var dimRewardAt: Double?
    private var decks: [String: [String]] = [:]
    private var lastGesture: [String: String] = [:]
    private var serpentGesture = 0

    init(defaults: UserDefaults = .standard, random: @escaping () -> Double = { Double.random(in: 0..<1) }) {
        self.defaults = defaults
        self.random = random
        pinned = defaults.object(forKey: "Pinned") == nil || defaults.bool(forKey: "Pinned")
        autoMove = defaults.bool(forKey: "AutoMove")
        soundEnabled = defaults.object(forKey: "Sound") == nil || defaults.bool(forKey: "Sound")
        let storedVolume = defaults.object(forKey: "Volume") == nil ? 100 : defaults.integer(forKey: "Volume")
        volume = (0...100).contains(storedVolume) ? storedVolume : 100
        let storedSize = defaults.object(forKey: "Size") == nil ? 1 : defaults.integer(forKey: "Size")
        size = (0...2).contains(storedSize) ? storedSize : 1
        if let state = defaults.dictionary(forKey: "MoodClock") {
            if let boxes = state["mood"] as? Int, (0...Self.maxMood).contains(boxes) { mood = boxes }
            pressure = state["pressure"] as? Bool ?? false
            let progress = state["progress"] as? Double ?? 0
            moodProgress = mood > 0 && progress >= 0 && progress < 1 ? progress : 0
            let active = state["pressureElapsed"] as? Double ?? 0
            pressureElapsed = pressure && active.isFinite ? max(0, active) : 0
            peEarned = max(0, state["peEarned"] as? Int ?? 0)
            egoUnlocked = peEarned >= Self.egoCost && (state["egoUnlocked"] as? Bool ?? false)
            if mood == 0 {
                let savedPhase = PetPhase(rawValue: state["phase"] as? String ?? "") ?? .kneeling
                phase = savedPhase != .human ? savedPhase : .kneeling
                let age = state["phaseAge"] as? Double ?? 0
                phaseAge = age.isFinite ? max(0, min(Self.rescueSeconds, age)) : 0
                let taps = max(0, state["rescueTaps"] as? Int ?? 0)
                switch phase {
                case .kneeling: rescueTaps = min(9, taps)
                case .serpent: rescueTaps = min(19, taps)
                case .recovering: rescueTaps = 20
                default: break
                }
                if phase != .serpent { pressure = false; pressureElapsed = 0 }
            }
        }
        switch phase {
        case .human: clip = pressure ? (poor ? "RepressCry" : "RepressHold") : "Idle"
        case .kneeling: clip = "Kneeling"
        case .transforming: clip = "Transforming"
        case .serpent: clip = pressure ? "SerpentRepressed" : "SerpentIdle"; actionIn = 3.5
        case .recovering: clip = "Recovering"
        }
        clipAge = phase == .serpent ? 0 : phaseAge
        idleDue = between(360, 600)
        magicIn = between(600, 900)
        rayIn = between(600, 900)
    }

    func save() {
        let state: [String: Any] = [
            "mood": mood, "progress": moodProgress, "pressure": pressure,
            "pressureElapsed": pressureElapsed, "peEarned": peEarned, "egoUnlocked": egoUnlocked,
            "phase": phase.rawValue, "rescueTaps": rescueTaps, "phaseAge": min(Self.rescueSeconds, phaseAge)
        ]
        defaults.set(state, forKey: "MoodClock")
    }

    func tick(_ dt: Double) {
        guard dt.isFinite, dt > 0 else { return }
        var remaining = dt
        while remaining > Self.epsilon {
            let portion = min(remaining, 0.10)
            advance(portion)
            remaining -= portion
        }
    }

    private func advance(_ dt: Double) {
        elapsed += dt
        clipAge += dt
        if phase != .human { phaseAge += dt }
        if bubbleUntil > 0 && due(elapsed, bubbleUntil) { hideBubble() }
        if departing {
            if clip == "Departure" && due(clipAge, 1.25) {
                play("Departed")
                emit("lifecycle", "quit")
            }
            return
        }
        let initialPhase = phase
        advanceMood(dt)
        if initialPhase == phase { advancePhase() }
        if phase == .human {
            advanceFocus(dt)
            advanceHuman(dt)
        } else if phase == .serpent {
            advanceSerpent()
        }
        advanceAmbient(dt)
        if phase != .human || pressure || moodProgress > 0 {
            saveIn -= dt
            if saveIn <= 0 { saveIn = 1; save() }
        }
    }

    private func advanceMood(_ dt: Double) {
        if phase != .human {
            if phase == .serpent && pressure { pressureElapsed += dt }
            return
        }
        if pressure { pressureElapsed += dt }
        if !pressure && focusRunning { return }
        var remaining = dt
        while remaining > Self.epsilon && mood > 0 {
            let period: Double = pressure ? (poor ? 60 : 180) : 300
            let toLoss = max(0, (1 - moodProgress) * period)
            if !due(remaining, toLoss) {
                moodProgress += remaining / period
                return
            }
            remaining -= toLoss
            moodProgress = 0
            changeMood(mood - 1)
        }
    }

    private func changeMood(_ value: Int) {
        let newMood = max(0, min(Self.maxMood, value))
        let delta = newMood - mood
        if delta == 0 { return }
        let wasPoor = poor
        mood = newMood
        if delta > 0 { peEarned += min(delta, Int.max - peEarned) }
        if mood == 0 {
            setPhase(.kneeling)
        } else if wasPoor != poor && phase == .human {
            if pressure {
                play(pressureClip)
            } else if !focusRunning {
                pendingMoodClip = poor ? "MoodFalter" : "MoodRecover"
            }
        }
        save()
        emit("mood", String(delta))
    }

    private var pressureClip: String {
        if phase == .serpent { return "SerpentRepressed" }
        return poor ? "RepressCry" : "RepressHold"
    }

    func setPressure(_ enabled: Bool) {
        guard canPressure, enabled != pressure, !departing else { return }
        pressure = enabled
        pressureElapsed = 0
        pendingMoodClip = nil
        if enabled && mood > 0 {
            moodProgress = 0
            changeMood(mood - 1)
        }
        if phase == .human || phase == .serpent {
            play(pressure ? pressureClip : baseClip)
            actionIn = max(3, actionIn)
        }
        emit("pressure", pressure ? "on" : "off")
        save()
    }

    func startFocus(_ seconds: Int) {
        guard phase == .human, !focusRunning, !departing, (1...59_999).contains(seconds) else { return }
        focusDuration = seconds
        focusRemaining = Double(seconds)
        focusSalutePending = false
        if !pressure && !pointerBusy && !wandHeld && !wandLeading && !longPerformance { play("InsightCharge") }
        emit("focus", "start")
    }

    func cancelFocus() {
        let hadFocus = focusRunning
        focusRemaining = 0
        focusSalutePending = false
        if hadFocus { emit("focus", "cancel") }
        if clip == "InsightCharge" && phase == .human { play(baseClip) }
    }

    private func advanceFocus(_ dt: Double) {
        if focusRunning {
            focusRemaining = max(0, focusRemaining - dt)
            if due(0, focusRemaining) {
                focusRemaining = 0
                let reward = focusDuration < 300 ? 1 : focusDuration < 600 ? 3 : 5
                emit("stars", "focus:\(reward):\(poor ? "dim" : "bright")")
                cue("MoodInsightComplete")
                emit("focus", "complete")
                focusSalutePending = reward == 5 && !poor
                if !focusSalutePending && clip == "InsightCharge" { play(baseClip) }
            } else if !pressure && !pointerBusy && !wandHeld && !wandLeading && !longPerformance && clip != "InsightCharge" {
                play("InsightCharge")
            }
        }
        if focusSalutePending && !pressure && !longPerformance && !pointerBusy && !wandHeld && !wandLeading {
            focusSalutePending = false
            if !poor { play("InsightSalute") }
        }
    }

    func collectStar(_ reward: Int) {
        guard phase == .human, reward > 0, !departing else { return }
        if reward == 2 {
            guard dimOffered, clip == "DimStarHold" else { return }
            dimOffered = false
            emit("stars", "hideDim")
            play("DimStarSurprise")
            dimRewardAt = elapsed + 2.70
        } else {
            changeMood(mood + min(reward, Self.maxMood))
        }
        cue("MoodStarCollected")
    }

    @discardableResult func extractEgo() -> Bool {
        guard !departing, !ordersLocked, canExtractEgo else { return false }
        egoOut = true
        egoUnlocked = true
        save()
        emit("ego", "extract")
        return true
    }

    func returnEgo() {
        guard egoOut else { return }
        egoOut = false
        emit("ego", "return")
    }

    func tapPet() {
        guard !departing, !longPerformance else { return }
        switch phase {
        case .human:
            if !focusRunning && !pressure { play(poor ? "QuietTouch" : "BlowKiss") }
        case .kneeling, .serpent:
            rescueTaps += 1
            emit("hit", String(rescueTaps))
            cue("MoodCorrosionHit")
            if phase == .kneeling && rescueTaps >= 10 { recover() }
            else if phase == .serpent && rescueTaps >= 20 { setPhase(.recovering) }
            else { save() }
        case .transforming, .recovering:
            break
        }
    }

    private func setPhase(_ next: PetPhase) {
        phase = next
        phaseAge = 0
        if next != .serpent { pressure = false; pressureElapsed = 0 }
        switch next {
        case .human:
            rescueTaps = 0
            grounded = true
            play(baseClip)
        case .kneeling:
            rescueTaps = 0
            cancelFocus()
            hideBubble()
            dimRewardAt = nil
            pendingMoodClip = nil
            emit("stars", "clear")
            play("Kneeling")
            cue("CorrosionCry")
        case .transforming:
            rescueTaps = 0
            play("Transforming")
        case .serpent:
            actionIn = 3.5
            travelIn = 2
            rayIn = between(600, 900)
            play(pressure ? pressureClip : baseClip)
        case .recovering:
            play("Recovering")
            cue("SerpentRecovery")
        }
        emit("phase", phase.rawValue)
        save()
    }

    private func advancePhase() {
        switch phase {
        case .kneeling:
            advancePhase(to: .transforming, after: Self.rescueSeconds)
        case .transforming:
            if voiceBeat < 0 && due(phaseAge, 1.58) { voiceBeat = 0; cue("CorrosionReveal") }
            advancePhase(to: .serpent, after: Self.transformSeconds)
        case .recovering:
            if due(phaseAge, Self.recoverySeconds) { recover() }
        case .human, .serpent:
            break
        }
    }

    private func advancePhase(to next: PetPhase, after duration: Double) {
        guard due(phaseAge, duration) else { return }
        let excess = max(0, phaseAge - duration)
        setPhase(next)
        phaseAge = excess
        clipAge = excess
    }

    private func recover() {
        moodProgress = 0
        let previousMood = mood
        mood = 10
        peEarned += min(mood - previousMood, Int.max - peEarned)
        setPhase(.human)
        actionIn = max(3, actionIn)
        travelIn = max(2, travelIn)
        emit("mood", String(mood - previousMood))
    }

    @discardableResult func request(_ action: String) -> Bool {
        lastRefusal = ""
        guard !departing else { return false }
        if action == "depart" {
            departing = true
            hideBubble()
            emit("stars", "clear")
            save()
            play("Departure")
            return true
        }
        if action == "arrival" {
            if phase == .human && !pressure { play("Arrival") }
            if phase == .kneeling { cue("CorrosionCry") }
            if phase == .recovering && phaseAge < 6.64 { cue("SerpentRecovery") }
            return true
        }
        if action == "escape" {
            if panelOpen { return false }
            if longPerformance { return false }
            if clip == "LoveShot" { play(baseClip); return true }
            return request("depart")
        }
        if action == "advanceLightSlash" {
            guard !castTimed, let stage = castStage, stage != .heartPose, stage != .fire, stage != .catchBreath else { return false }
            nextCastStage()
            return true
        }
        if ["magic", "rhythm", "lightSlash"].contains(action) { return requestMagic(action) }
        if action == "Drag" || action == "drop" || action == "Walk" || action == "Fly" || action == "idle" {
            return requestMovement(action)
        }
        guard phase == .human, !pressure, !longPerformance else { return false }
        switch action {
        case "ArcanaRhythm":
            guard !pointerBusy, !wandHeld else { return false }
            playRhythm()
        case "LoveHate", "manualLightSlash":
            guard !pointerBusy, !wandHeld else { return false }
            beginCast(timed: action == "LoveHate")
        case "Cheer", "Surprise", "Focus":
            emit("face", action)
        case "Greet", "Hop", "Cast", "HeartDance", "LoveShot":
            guard !pointerBusy, !wandHeld else { return false }
            play(action == "Greet" && !grounded ? "GreetAir" : action)
        default:
            guard Self.groundDeck.contains(action) || Self.airDeck.contains(action) ||
                    Self.lowGroundDeck.contains(action) || Self.lowAirDeck.contains(action) else { return false }
            guard !focusRunning, !pointerBusy, !wandHeld else { return false }
            play(action, automatic: true)
            actionIn = max(actionIn, (Self.durations[action] ?? 0) + 3)
        }
        return true
    }

    private func requestMagic(_ action: String) -> Bool {
        if phase != .human { return reject("异想体正处于侵蚀中。") }
        if pressure { return reject("取消压迫后即可表演。") }
        if focusRunning { return reject("洞察结束后即可表演。") }
        if pointerBusy || wandHeld { return reject("松开异想体和星杖后即可表演。") }
        if busy || dimRewardAt != nil { return reject("请等当前动作结束。") }
        if action == "magic" { play("MoodMagicReady"); cue("MoodMagicCircle") }
        else if action == "rhythm" && good { playRhythm() }
        else if action == "lightSlash" && mood == Self.maxMood { beginCast(timed: true) }
        else { play(poor ? "MagicRefusalSad" : "MagicRefusalShrug") }
        return true
    }

    private func reject(_ reason: String) -> Bool {
        lastRefusal = reason
        emit("notice", reason)
        return false
    }

    private func requestMovement(_ action: String) -> Bool {
        guard (phase == .human || phase == .serpent), !longPerformance else { return false }
        if pressure { return action == "Drag" || action == "drop" }
        let serpent = phase == .serpent
        switch action {
        case "Drag": play(serpent ? "SerpentDrag" : "Drag")
        case "drop": play(serpent ? (grounded ? "SerpentLand" : "SerpentHover") : (grounded ? "Land" : "Hover"))
        case "idle": play(baseClip)
        default: play(serpent ? "Serpent" + action : action, automatic: true)
        }
        return true
    }

    private func interruptAutomatic() {
        if automatic { play(baseClip) }
    }

    @discardableResult func setMovementClip(_ name: String) -> Bool {
        guard !departing, !pressure, !longPerformance, phase == .human || phase == .serpent else { return false }
        guard clip == baseClip || automatic || ["Drag", "SerpentDrag", "FollowWandGround", "FollowWandAir"].contains(clip) else { return false }
        switch name {
        case "Walk", "Fly", "idle", "drop": return requestMovement(name)
        case "Turn", "TurnAir", "FollowWandGround", "FollowWandAir":
            guard phase == .human && !focusRunning else { return false }
            if clip != name { play(name, automatic: true) }
            return true
        default: return false
        }
    }

    @discardableResult func requestKey(_ key: Int, shift: Bool = false, control: Bool = false,
                                       option: Bool = false, repeated: Bool = false) -> Bool {
        if longPerformance {
            if key == 11 && !repeated { _ = request("advanceLightSlash") }
            return (2...12).contains(key)
        }
        switch key {
        case 2:
            guard !repeated else { return true }
            let action: String
            if option && !control { action = shift ? (grounded ? "HeartAche" : "BrushTear") : (grounded ? "SideSit" : "BreezeGlide") }
            else if control { action = shift ? (grounded ? "EarListen" : "KneeFloat") : (grounded ? "SkirtSalute" : "StarWish") }
            else if shift {
                guard grounded else { return false }
                action = "BeatPractice"
            } else { action = grounded ? "RibbonRehearsal" : "StarMap" }
            return request(action)
        case 3: return request("Greet")
        case 4: return request("Hop")
        case 5: return request("Cast")
        case 6: return repeated || request("Cheer")
        case 7: return repeated || request("Surprise")
        case 8: return repeated || request("Focus")
        case 9: return repeated || request("HeartDance")
        case 10: return repeated || request("LoveShot")
        case 11: return repeated || request(shift ? "manualLightSlash" : "LoveHate")
        case 12: return repeated || request("ArcanaRhythm")
        default: return false
        }
    }

    private func play(_ name: String, automatic: Bool = false, keepCast: Bool = false) {
        if name != "DimStarHold" && dimOffered {
            dimOffered = false
            emit("stars", "hideDim")
        }
        if !keepCast { castStage = nil }
        clip = name
        clipAge = 0
        voiceBeat = -1
        self.automatic = automatic
        emit("audio", "")
        emit("clip", name)
        switch name {
        case "BlowKiss", "SerpentBite", "SerpentRay": cue(name)
        case "HeartDance": cue("Entrance")
        case "Greet", "Cast": emit("chime", name)
        default: break
        }
    }

    private func playRhythm() {
        alternatesJustice.toggle()
        play("ArcanaRhythm")
        cue(alternatesJustice ? "RhythmJustice" : "RhythmLove")
    }

    private func beginCast(timed: Bool) {
        castTimed = timed
        castStage = .chant
        castStageAge = 0
        castHoldAudio = false
        play(timed ? "LoveHate" : "LoveHateChant", keepCast: true)
        emit("castStage", PetCastStage.chant.rawValue)
        cue(timed ? "LoveHate" : "Chant")
    }

    private func nextCastStage() {
        guard let stage = castStage,
              let i = PetCastStage.allCases.firstIndex(of: stage),
              i + 1 < PetCastStage.allCases.count else { return }
        let next = PetCastStage.allCases[i + 1]
        castStage = next
        castStageAge = 0
        castHoldAudio = false
        voiceBeat = -1
        if !castTimed {
            play("LoveHate" + next.rawValue, keepCast: true)
            if next != .catchBreath { cue(next.rawValue) }
        } else if next == .catchBreath {
            emit("audio", "")
        }
        emit("castStage", next.rawValue)
    }

    private func advanceCast(_ dt: Double) {
        guard let stage = castStage else { return }
        castStageAge += dt
        if voiceBeat < 0 && due(castStageAge, stage == .fire ? 0.45 : 0.80) {
            voiceBeat = 0
            if !panelOpen, let line = Self.chants[stage] {
                showBubble(line, seconds: stage == .fire ? 5 : stage.duration - castStageAge)
            }
        }
        if !due(castStageAge, stage.duration) { return }
        if stage == .catchBreath { play(baseClip); return }
        if castTimed || stage == .heartPose || stage == .fire {
            let excess = max(0, castStageAge - stage.duration)
            nextCastStage()
            castStageAge = excess
            if !castTimed { clipAge = excess }
        } else if !castHoldAudio {
            castHoldAudio = true
            cue("ChargeHold")
        }
    }

    private func advanceHuman(_ dt: Double) {
        if let reward = dimRewardAt, due(elapsed, reward) {
            dimRewardAt = nil
            changeMood(mood + 2)
        }
        if pressure { return }
        if castStage != nil {
            advanceCast(dt)
            return
        }
        if clip == "ArcanaRhythm" {
            if voiceBeat < 0 && due(clipAge, 0.55) {
                voiceBeat = 0
                if !panelOpen { showBubble(alternatesJustice ? "以正义之名！" : "要用爱！", seconds: 5) }
            }
            if voiceBeat == 0 && due(clipAge, 3.20) {
                voiceBeat = 1
                if !panelOpen { showBubble("阿卡纳律动！", seconds: 5) }
            }
        } else if clip == "HeartDance" && voiceBeat < 0 && due(clipAge, 1.05) {
            voiceBeat = 0
            if !panelOpen { showBubble(Self.entrance, seconds: 5) }
        } else if (clip == "MagicRefusalSad" || clip == "MagicRefusalShrug") && voiceBeat < 0 && due(clipAge, 0.18) {
            voiceBeat = 0
            if !panelOpen { showBubble(clip == "MagicRefusalSad" ? "呜~不行" : "还不可以哦~", seconds: 3) }
        }
        if clip == "MoodMagicReady" && due(clipAge, 4) {
            play(poor ? "DimStarHold" : "ScatterStars")
            return
        }
        if clip == "ScatterStars" && voiceBeat < 0 && due(clipAge, 0.76) {
            voiceBeat = 0
            if !poor { emit("stars", "bright:\(1 + index(3))"); cue("MoodStarAppears") }
        }
        if clip == "DimStarHold" && !dimOffered && due(clipAge, 0.45) {
            dimOffered = true
            emit("stars", "dim:1")
        }
        if let duration = Self.durations[clip], due(clipAge, duration), clip != baseClip {
            play(baseClip)
        }
        if let next = pendingMoodClip, !focusRunning, !pointerBusy, !wandHeld, !wandLeading,
           clip == baseClip || automatic {
            pendingMoodClip = nil
            play(next)
        }
    }

    private func advanceSerpent() {
        if pressure || !clip.hasPrefix("Serpent") { return }
        if let duration = Self.durations[clip], due(clipAge, duration), clip != baseClip {
            play(baseClip)
        }
    }

    private func advanceAmbient(_ dt: Double) {
        guard (phase == .human || phase == .serpent), !pressure, !focusRunning, !pointerBusy, !wandHeld, !wandLeading, !panelOpen else { return }
        if phase == .human && (longPerformance || Self.ambientBlockingClips.contains(clip)) { return }
        if phase == .human && clip == baseClip && bubbleUntil == 0 {
            if openingPending && due(elapsed, 12) {
                openingPending = false
                showBubble(pickLine(poor ? Self.quietArrivals : Self.arrivals), seconds: 8)
            } else if due(elapsed, idleDue) {
                idleDue = elapsed + between(360, 600)
                showBubble(pickLine(poor ? Self.down : good ? Self.happy : Self.calm), seconds: 10)
            }
        }
        actionIn -= dt
        if phase == .human && (clip == baseClip || automatic) && dimRewardAt == nil { magicIn -= dt }
        if phase == .serpent { rayIn -= dt }
        if clip != baseClip { return }
        if phase == .human && magicIn <= 0 {
            magicIn = between(600, 900)
            play("MoodMagicReady")
            cue("MoodMagicCircle")
        } else if phase == .serpent && (actionIn <= 0 || rayIn <= 0) {
            let gesture: String
            if rayIn <= 0 {
                gesture = "SerpentRay"
                rayIn = between(600, 900)
            } else {
                gesture = Self.serpentDeck[serpentGesture % Self.serpentDeck.count]
                serpentGesture += 1
            }
            play(gesture, automatic: true)
            actionIn = between(7, 14) + (gesture == "SerpentRay" ? 15 : 0)
        } else if phase == .human && actionIn <= 0 {
            play(nextGesture(), automatic: true)
            actionIn = between(18, 33)
        } else if autoMove {
            travelIn -= dt
            if travelIn <= 0 {
                travelIn = between(3, 8)
                emit("roam", "move")
            }
        }
    }

    private func nextGesture() -> String {
        let key = (grounded ? "ground" : "air") + (poor ? "poor" : "")
        var deck = decks[key] ?? []
        if deck.isEmpty {
            deck = grounded ? (poor ? Self.lowGroundDeck : Self.groundDeck) : (poor ? Self.lowAirDeck : Self.airDeck)
            for i in (1..<deck.count).reversed() { deck.swapAt(i, index(i + 1)) }
            if deck.last == lastGesture[key] { deck.swapAt(0, deck.count - 1) }
        }
        let next = deck.removeLast()
        decks[key] = deck
        lastGesture[key] = next
        return next
    }

    private func emit(_ name: String, _ value: String) { onEvent?(name, value) }
    private func cue(_ name: String) { emit("audio", name) }
    private func due(_ age: Double, _ target: Double) -> Bool { age + Self.epsilon >= target }
    private func between(_ lower: Double, _ upper: Double) -> Double { lower + (upper - lower) * random() }
    private func index(_ count: Int) -> Int { max(0, min(count - 1, Int(random() * Double(count)))) }
    private func pickLine(_ lines: [String]) -> String {
        let candidates = lines.filter { $0 != lastLine }
        return candidates[index(candidates.count)]
    }
    private func hideBubble() {
        if bubbleUntil > 0 { emit("bubble", "") }
        bubbleUntil = 0
    }
    private func showBubble(_ line: String, seconds: Double) {
        if seconds <= 0 { return }
        lastLine = line
        bubbleUntil = elapsed + seconds
        emit("bubble", line)
    }

    // Motion lengths shared with the Windows QueenMotion and SerpentPetMotion tables.
    private static let durations: [String: Double] = [
        "Arrival": 1.55, "Greet": 4, "GreetAir": 4, "Hop": 4, "Cast": 4, "Land": 0.82,
        "BlowKiss": 2.86, "QuietTouch": 2.35, "Look": 2.4, "WandCheck": 2.8, "Twirl": 2.2,
        "Curtsy": 2.4, "ToeTap": 2.2, "CheerBounce": 1.95, "StarPeek": 2.85, "HeadDroop": 3.05,
        "AirLookAround": 3.35, "AirSigh": 3.2, "StarCircle": 3.2, "HeelFlick": 2.5,
        "RibbonRehearsal": 8.8, "BeatPractice": 10.2, "StarMap": 10.8, "SkirtSalute": 6.4,
        "StarWish": 7.6, "EarListen": 6.8, "KneeFloat": 8, "BreezeGlide": 7.8, "SideSit": 7.8,
        "BrushTear": 7.2, "HeartAche": 6.9, "ArcanaRhythm": 7.2, "LoveShot": 1.82,
        "ScatterStars": 1.82, "DimStarHold": 20.45, "DimStarSurprise": 2.70, "MoodFalter": 1.6,
        "MoodRecover": 1.6, "MagicRefusalShrug": 2.34, "MagicRefusalSad": 2.34, "HeartDance": 8.4,
        "InsightSalute": 2.75, "SerpentLand": 0.82, "SerpentBite": 1.8, "SerpentLook": 1.8,
        "SerpentTail": 1.8, "SerpentRuffle": 1.8, "SerpentPaw": 1.8, "SerpentYawn": 1.8,
        "SerpentWingLeap": 2.8, "SerpentPounce": 2.8, "SerpentTailDisplay": 2.8, "SerpentRay": 16.8
    ]
    private static let groundDeck = ["CheerBounce", "Look", "StarPeek", "WandCheck", "Curtsy", "ToeTap",
                               "RibbonRehearsal", "BeatPractice", "SkirtSalute", "EarListen", "SideSit"]
    private static let airDeck = ["AirLookAround", "Twirl", "StarCircle", "HeelFlick", "StarMap",
                            "StarWish", "KneeFloat", "BreezeGlide"]
    private static let lowGroundDeck = ["HeadDroop", "HeartAche"]
    private static let lowAirDeck = ["AirSigh", "BrushTear"]
    private static let serpentDeck = ["SerpentBite", "SerpentLook", "SerpentTail", "SerpentRuffle", "SerpentPaw",
                                "SerpentYawn", "SerpentWingLeap", "SerpentPounce", "SerpentTailDisplay"]
    private static let ambientBlockingClips: Set<String> = [
        "LoveShot", "MoodMagicReady", "ScatterStars", "DimStarHold", "DimStarSurprise",
        "MoodFalter", "MoodRecover", "MagicRefusalShrug", "MagicRefusalSad"
    ]

    // Local lines from desktop/QueenVoice.cs in the Windows edition.
    private static let entrance = "以爱与正义之名～此时此地，闪亮登场！"
    private static let chosen = "为了维护世界的和平……我被选中了。"
    private static let lost = "我是……怎么到这里来的？"
    private static let arrivals = ["这里是什么地方呀？", entrance, "异界……？这里也充满了魔法吗？", chosen]
    private static let quietArrivals = ["……这里也是，这么安静。", lost, "我讨厌这个安静的地方，世界不可能这么和平……"]
    private static let happy = [
        "你知道胜利意味着什么吗？哎嘿嘿~世界真是美好！",
        "有什么需要尽管通知我！我可以帮上忙的！",
        "当你陷入危险时，记得向我呼救噢！",
        "任何时候都可以向我求助噢~！",
        "别担心！我会助你一臂之力的！",
        "大家都平安？嘿嘿，那我就放心了！",
        "你知道我最喜欢听到什么消息吗？就是大家都平安啦！"
    ]
    private static let calm = [
        "当你陷入危险时，记得向我呼救噢！",
        "有什么需要尽管通知我！我可以帮上忙的！",
        chosen, lost,
        "昨晚发生了什么……我不记得了……",
        "这里很安静，也很和平。这样很好，对吧？",
        "你觉得，坏蛋也会有想保护的人吗？"
    ]
    private static let down = [
        "还好吧，世界依旧很和平……这里也是……",
        "轮到我了……吗？",
        "我到底为何而存在……",
        "为什么大家都那么幸福？这样一来我什么都做不了。",
        "有人告诉我，世界上已经没有坏蛋了，这是真的吗……",
        "明明是我一直盼着的和平。为什么我却……",
        "如果大家都用不上魔法了……那我呢？"
    ]
    private static let chants: [PetCastStage: String] = [
        .chargeOne: "比正义更为湛蓝者、比爱更为殷红者，",
        .chargeTwo: "以埋葬于命运之人的名义，我于此光芒中起誓，",
        .chargeThree: "向阻于我们身前的可憎之存在们，集合你我之力，展现伟大的爱之力吧！",
        .fire: "阿卡纳光破斩！"
    ]
}
