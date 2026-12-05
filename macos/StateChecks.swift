import Foundation

private struct StateCheckFailure: LocalizedError {
    let check: String
    var errorDescription: String? { "State check failed: " + check }
}

func runStateChecks() throws {
    let suite = "QueenPet.StateChecks." + UUID().uuidString
    guard let defaults = UserDefaults(suiteName: suite) else {
        throw StateCheckFailure(check: "isolated defaults")
    }
    defer { defaults.removePersistentDomain(forName: suite) }

    func verify(_ condition: @autoclosure () -> Bool, _ check: String) throws {
        if !condition() { throw StateCheckFailure(check: check) }
    }
    func fresh() -> PetState {
        defaults.removePersistentDomain(forName: suite)
        return PetState(defaults: defaults, random: { 0 })
    }
    func savedState(mood: Int, pe: Int = 0) -> PetState {
        defaults.removePersistentDomain(forName: suite)
        defaults.set(["mood": mood, "peEarned": pe], forKey: "MoodClock")
        return PetState(defaults: defaults, random: { 0 })
    }

    var state = fresh()
    try verify(state.mood == 15 && state.phase == .human && state.focusDuration == 1500 &&
               state.pinned && state.soundEnabled && !state.autoMove && state.scale == 1, "ordinary defaults")
    state.pinned = false
    state.autoMove = true
    state.soundEnabled = false
    state.volume = 27
    state.size = 2
    let reopenedSettings = PetState(defaults: defaults)
    try verify(!reopenedSettings.pinned && reopenedSettings.autoMove && !reopenedSettings.soundEnabled &&
               reopenedSettings.volume == 27 && reopenedSettings.scale == 1.30, "settings persist")

    state = fresh()
    var events: [String] = []
    state.onEvent = { events.append($0 + "=" + $1) }
    state.tick(11.9)
    try verify(!events.contains(where: { $0.hasPrefix("bubble=") }), "opening delay")
    state.tick(0.1)
    try verify(events.contains("bubble=这里是什么地方呀？"), "opening line")
    state.tick(108)
    state.startFocus(300)
    state.tick(299.9)
    try verify(state.focusRunning && state.mood == 15, "focus pauses natural loss")
    state.tick(0.1)
    try verify(!state.focusRunning && events.contains("stars=focus:3:bright"), "five-minute reward threshold")
    state.tick(179.9)
    try verify(state.mood == 15, "fractional decay clock resumed")
    state.tick(0.1)
    try verify(state.mood == 14, "natural decay on resumed clock")
    state.startFocus(1)
    state.cancelFocus()
    state.tick(1)
    try verify(!events.contains("stars=focus:1:bright"), "canceled insight grants no star")

    state = savedState(mood: 11)
    state.setPressure(true)
    try verify(state.mood == 10 && state.clip == "RepressHold", "immediate pressure loss")
    state.tick(179.9)
    try verify(state.mood == 10, "fair pressure rate")
    state.tick(0.1)
    try verify(state.mood == 9 && state.clip == "RepressCry", "pressure crosses into poor")
    state.startFocus(90)
    state.tick(60)
    try verify(state.mood == 8 && state.focusRunning, "pressure still decays during insight")
    state.setPressure(false)
    try verify(state.pressureElapsed == 0 && state.focusRunning, "cancel pressure preserves insight")

    state = savedState(mood: 9)
    events = []
    state.onEvent = { events.append($0 + "=" + $1) }
    try verify(state.request("lightSlash") && state.clip == "MagicRefusalSad", "poor magic refusal")
    state.tick(0.2)
    try verify(events.contains("bubble=呜~不行"), "local magic refusal line")
    state.tick(2.14)
    try verify(state.request("magic"), "star magic available at poor mood")
    state.tick(4.45)
    try verify(events.contains("stars=dim:1"), "dim star prompt")
    state.collectStar(2)
    try verify(state.mood == 9 && state.clip == "DimStarSurprise", "dim reward waits for reaction")
    state.tapPet()
    state.tick(2.70)
    try verify(state.mood == 11 && state.peEarned == 2, "interrupted dim reaction pays once")
    state.collectStar(2)
    try verify(state.mood == 11, "dim star cannot pay twice")

    state = savedState(mood: 21, pe: 69)
    try verify(!state.canExtractEgo && !state.extractEgo(), "EGO costs 70")
    state.collectStar(5)
    try verify(state.mood == 22 && state.peEarned == 70, "PE-BOX uses actual capped gain")
    try verify(state.extractEgo() && state.egoOut && state.peAvailable == 0, "first extraction spends once")
    try verify(!state.extractEgo(), "only one EGO instance")
    state.returnEgo()
    try verify(state.extractEgo() && state.peAvailable == 0, "free re-extraction")
    let reopenedEgo = PetState(defaults: defaults)
    try verify(reopenedEgo.egoUnlocked && !reopenedEgo.egoOut && reopenedEgo.canExtractEgo, "EGO unlock survives restart")

    state = savedState(mood: 1)
    state.setPressure(true)
    try verify(state.phase == .kneeling && !state.pressure, "corrosion replaces human pressure")
    for _ in 0..<9 { state.tapPet() }
    try verify(state.phase == .kneeling && state.rescueTaps == 9, "ninth kneeling tap")
    state.tapPet()
    try verify(state.phase == .human && state.mood == 10 && state.peEarned == 10, "tenth kneeling tap")

    state = savedState(mood: 1)
    state.setPressure(true)
    state.tick(19.9)
    try verify(state.phase == .kneeling, "kneeling before 20 seconds")
    state.tick(0.10)
    try verify(state.phase == .transforming && state.ordersLocked && !state.canPressure, "20-second transition")
    state.tapPet()
    try verify(state.rescueTaps == 0, "transition rejects taps")
    state.tick(2.85)
    try verify(state.phase == .serpent && state.ordersLocked && state.canPressure, "serpent work restrictions")
    for _ in 0..<19 { state.tapPet() }
    state.save()
    state = PetState(defaults: defaults, random: { 0 })
    try verify(state.phase == .serpent && state.rescueTaps == 19, "serpent phase and taps persist")
    state.tapPet()
    try verify(state.phase == .recovering, "twentieth serpent tap")
    state.tick(15.91)
    try verify(state.phase == .recovering, "ten-second rest following recovery landing")
    state.tick(0.01)
    try verify(state.phase == .human && state.mood == 10 && state.peEarned == 10, "serpent recovery returns mood to 10")

    state = savedState(mood: 22)
    events = []
    state.onEvent = { events.append($0 + "=" + $1) }
    try verify(state.request("lightSlash") && state.longPerformance, "full mood slash")
    state.tapPet()
    try verify(!state.request("Drag") && !state.request("escape") && state.longPerformance, "cast protects against regular input")
    state.tick(46.8)
    try verify(state.castStage == .catchBreath && state.longPerformance, "rest remains protected")
    state.tick(10)
    try verify(!state.longPerformance, "full choreography completes")
    try verify(events.contains("bubble=阿卡纳光破斩！"), "slash callout")
    try verify(state.requestKey(11, shift: true) && state.castStage == .chant, "manual cast shortcut")
    state.tick(4)
    try verify(state.castStage == .chant && events.contains("audio=ChargeHold"), "manual charge waits")
    _ = state.requestKey(11)
    try verify(state.castStage == .chargeOne && state.clip == "LoveHateChargeOne", "manual stage advance")
    state.setPressure(true)
    try verify(!state.longPerformance && state.pressure && state.mood == 21, "pressure interrupts a protected cast")

    state = fresh()
    try verify(state.requestKey(2) && state.clip == "RibbonRehearsal", "ground F2")
    state.grounded = false
    try verify(!state.requestKey(2, shift: true), "no airborne Shift F2")
    try verify(state.requestKey(2, shift: true, option: true) && state.clip == "BrushTear", "airborne Option Shift F2")
    try verify(state.requestKey(2, shift: true, control: true) && state.clip == "KneeFloat", "airborne Control Shift F2")
    try verify(state.requestKey(12) && state.clip == "ArcanaRhythm", "rhythm shortcut bypasses menu mood gate")
}
