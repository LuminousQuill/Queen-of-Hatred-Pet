import AppKit
import ImageIO

struct SpritePoint: Decodable {
    let x: CGFloat
    let y: CGFloat
    var point: NSPoint { NSPoint(x: x, y: y) }
}
struct HandSample: Decodable { let t: Double; let x: CGFloat; let y: CGFloat }
struct WandSample: Decodable { let t: Double; let x: CGFloat; let y: CGFloat; let angle: CGFloat; let opacity: CGFloat; let headX: CGFloat; let headY: CGFloat }
struct Pose: Decodable {
    let file: String
    let duration: Double
    let castOrigin: SpritePoint?
    let shotOrigin: SpritePoint?
    let wand: [WandSample]?
    let dimHand: [HandSample]?
}

private func sampleIndex(_ count: Int, _ time: Double, _ end: (Int) -> Double) -> Int {
    var lo = 0, hi = count
    while lo < hi {
        let m = (lo + hi) / 2
        if end(m) <= time { lo = m + 1 } else { hi = m }
    }
    return lo
}

final class SpriteFrame {
    let image: CGImage
    private let maskWidth = 233, maskHeight = 179
    private lazy var mask: [UInt8] = {
        var bits = [UInt8](repeating: 0, count: maskWidth * maskHeight * 4)
        bits.withUnsafeMutableBytes { data in
            guard let ctx = CGContext(data: data.baseAddress, width: maskWidth, height: maskHeight,
                bitsPerComponent: 8, bytesPerRow: maskWidth * 4, space: CGColorSpaceCreateDeviceRGB(),
                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue) else { return }
            ctx.interpolationQuality = .low
            ctx.draw(image, in: CGRect(x: 0, y: 0, width: maskWidth, height: maskHeight))
        }
        return bits
    }()
    init(_ image: CGImage) { self.image = image }
    func covers(_ p: NSPoint) -> Bool {
        guard p.x >= 0, p.x < 465, p.y >= 0, p.y < 358 else { return false }
        return mask[(min(maskHeight - 1, Int(p.y / 358 * CGFloat(maskHeight))) * maskWidth +
                    min(maskWidth - 1, Int(p.x / 465 * CGFloat(maskWidth)))) * 4 + 3] > 40
    }
}

#if CATALINA
// Catalina's ImageIO cannot supply animated WebP frames. libwebp composites
// each delta onto a reusable canvas, so cached frames must own their pixels.
private final class WebPReader {
    private let bytes: NSData
    private let decoder: OpaquePointer
    private var nextIndex = 0
    let count: Int

    init?(_ data: Data) {
        let backing = data as NSData
        var input = WebPData()
        input.bytes = backing.bytes.assumingMemoryBound(to: UInt8.self)
        input.size = backing.length
        var options = WebPAnimDecoderOptions()
        guard WebPAnimDecoderOptionsInit(&options) != 0 else { return nil }
        options.color_mode = MODE_rgbA
        guard let reader = WebPAnimDecoderNew(&input, &options) else { return nil }
        var info = WebPAnimInfo()
        guard WebPAnimDecoderGetInfo(reader, &info) != 0,
              info.canvas_width == 465, info.canvas_height == 358 else {
            WebPAnimDecoderDelete(reader)
            return nil
        }
        bytes = backing
        decoder = reader
        count = Int(info.frame_count)
    }
    deinit { WebPAnimDecoderDelete(decoder) }

    func image(at index: Int) -> CGImage? {
        if index < nextIndex {
            WebPAnimDecoderReset(decoder)
            nextIndex = 0
        }
        var pixels: UnsafeMutablePointer<UInt8>?
        var timestamp: Int32 = 0
        while nextIndex <= index {
            guard WebPAnimDecoderGetNext(decoder, &pixels, &timestamp) != 0 else { return nil }
            nextIndex += 1
        }
        guard let pixels = pixels,
              let provider = CGDataProvider(data: Data(bytes: pixels, count: 465 * 358 * 4) as CFData) else { return nil }
        return CGImage(width: 465, height: 358, bitsPerComponent: 8, bitsPerPixel: 32,
            bytesPerRow: 465 * 4, space: CGColorSpaceCreateDeviceRGB(),
            bitmapInfo: CGBitmapInfo(rawValue: CGImageAlphaInfo.premultipliedLast.rawValue),
            provider: provider, decode: nil, shouldInterpolate: true, intent: .defaultIntent)
    }
}
#endif

private final class AnimatedSprite {
    #if CATALINA
    let source: WebPReader
    #else
    let source: CGImageSource
    #endif
    let ends: [Double]
    let pose: Pose
    init?(pose: Pose, url: URL) {
        guard let data = try? Data(contentsOf: url, options: .mappedIfSafe) else { return nil }
        #if CATALINA
        guard let reader = WebPReader(data) else { return nil }
        let count = reader.count
        #else
        let flags = [kCGImageSourceShouldCache: false] as CFDictionary
        guard let reader = CGImageSourceCreateWithData(data as CFData, flags) else { return nil }
        let count = CGImageSourceGetCount(reader)
        #endif
        guard count > 1 else { return nil }
        // WebP stores the duration of each frame in milliseconds in its ANMF chunk.
        var timestamps: [Double] = [], offset = 12, elapsed = 0.0
        while offset + 8 <= data.count {
            let len = (0..<4).reduce(0) { $0 | Int(data[offset + 4 + $1]) << ($1 * 8) }
            guard len <= data.count - offset - 8 else { return nil }
            if data[offset] == 65, data[offset+1] == 78, data[offset+2] == 77, data[offset+3] == 70, len >= 16 {
                let t = offset + 20
                elapsed += Double(Int(data[t]) | Int(data[t+1]) << 8 | Int(data[t+2]) << 16) / 1000
                timestamps.append(elapsed)
            }
            offset += 8 + len + (len % 2)
        }
        guard timestamps.count == count, elapsed > 0 else { return nil }
        source = reader; self.pose = pose; ends = timestamps
    }
}

final class Motions {
    let poses: [String: Pose]
    private let directory: URL
    private let sources = NSCache<NSString, AnimatedSprite>()
    private let frames = NSCache<NSString, SpriteFrame>()
    init(_ directory: URL) throws {
        self.directory = directory
        poses = try JSONDecoder().decode([String: Pose].self, from: Data(contentsOf: directory.appendingPathComponent("motions.json")))
        sources.countLimit = 4
        frames.totalCostLimit = 28 * 1024 * 1024
    }
    func key(_ clip: String, air: Bool, poor: Bool) -> String {
        let options = [(air && poor) ? clip+"AirPoor" : "", poor ? clip+"Poor" : "", air ? clip+"Air" : "", clip]
        return options.first { poses[$0] != nil } ?? clip
    }
    func frame(_ key: String, at age: Double, loop: Bool) -> SpriteFrame? {
        guard let pose = poses[key], pose.duration > 0 else { return nil }
        let sprite: AnimatedSprite
        if let loaded = sources.object(forKey: key as NSString) { sprite = loaded }
        else {
            guard let new = AnimatedSprite(pose: pose, url: directory.appendingPathComponent(pose.file)) else { return nil }
            sources.setObject(new, forKey: key as NSString); sprite = new
        }
        let time = loop ? max(0,age).truncatingRemainder(dividingBy: pose.duration) : max(0,age)
        let index = min(sprite.ends.count - 1, sampleIndex(sprite.ends.count, time) { sprite.ends[$0] })
        let id = "\(key):\(index)" as NSString
        if let stored = frames.object(forKey: id) { return stored }
        #if CATALINA
        guard let cg = sprite.source.image(at: index) else { return nil }
        #else
        guard let cg = CGImageSourceCreateImageAtIndex(sprite.source, index, [kCGImageSourceShouldCacheImmediately: true] as CFDictionary) else { return nil }
        #endif
        let f = SpriteFrame(cg); frames.setObject(f, forKey: id, cost: cg.bytesPerRow*cg.height); return f
    }
    func wand(_ pose: Pose, age: Double) -> WandSample? {
        guard let w = pose.wand, !w.isEmpty else { return nil }
        let i = max(0,sampleIndex(w.count, age) { w[$0].t } - 1)
        let a = w[i], b = w[min(i+1,w.count-1)]
        let t = CGFloat(max(0,min(1,(age - a.t) / max(0.0001,b.t-a.t))))
        let diff = (b.angle-a.angle).truncatingRemainder(dividingBy: 360)
        let angle = a.angle + (diff > 180 ? diff-360 : (diff < -180 ? diff+360 : diff)) * t
        return WandSample(t: age, x: a.x+(b.x-a.x)*t, y: a.y+(b.y-a.y)*t, angle: angle, opacity: a.opacity+(b.opacity-a.opacity)*t,
                          headX: a.headX+(b.headX-a.headX)*t, headY: a.headY+(b.headY-a.headY)*t)
    }
    func hand(_ pose: Pose, age: Double) -> NSPoint? {
        guard let h = pose.dimHand, !h.isEmpty else { return nil }
        let s = h[max(0,sampleIndex(h.count,age) { h[$0].t } - 1)]
        return NSPoint(x: s.x, y: s.y)
    }
}
