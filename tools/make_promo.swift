// Turns recorded promo frames into an MP4, using only what ships with macOS.
//   swift tools/make_promo.swift <frames folder> <out.mp4>
// The folder holds f00000.png... (480x270, 30 per second), scenes.txt ("name start count" per line) and music.wav.
// Frames are scaled up by a whole number with hard pixel edges (to 1920x1080, or 1080x1920 for tall clips), scenes dip briefly to black, and the music goes in as AAC.
import AVFoundation
import CoreGraphics
import ImageIO

let args = CommandLine.arguments
guard args.count >= 3 else { print("usage: make_promo.swift <frames folder> <out.mp4>"); exit(1) }
let dir = URL(fileURLWithPath: args[1]), out = URL(fileURLWithPath: args[2])
let fps: Int32 = 30

// which frames start a new scene (a cut between two shots of the same screen doesn't count)
var cuts = Set<Int>(), total = 0
if let text = try? String(contentsOf: dir.appendingPathComponent("scenes.txt"), encoding: .utf8) {
    var last = ""
    for line in text.split(separator: "\n") {
        let p = line.split(separator: " "); guard p.count == 3, let s = Int(p[1]), let n = Int(p[2]) else { continue }
        let name = String(p[0]).split(separator: "_").first.map(String.init) ?? ""
        if s > 0 && name != last && !(last == "cast" && name == "reel") && !(last == "reel" && name == "catch") && !(last == "roulette" && name == "spin") && !(last == "summit" && name == "sled") && !(last == "casino" && name == "roulette") { cuts.insert(s) }
        last = name; total = max(total, s + n)
    }
}
let frames = (try FileManager.default.contentsOfDirectory(atPath: dir.path)).filter { $0.hasPrefix("f") && $0.hasSuffix(".png") }.sorted()
// scaled up by a whole number, so the long side is 1920: 480x270 becomes 1920x1080, a tall 360x640 becomes 1080x1920
var W = 1920, H = 1080
if let f = frames.first, let s = CGImageSourceCreateWithURL(dir.appendingPathComponent(f) as CFURL, nil), let i = CGImageSourceCreateImageAtIndex(s, 0, nil) {
    let k = max(1, 1920 / max(i.width, i.height)); W = i.width * k; H = i.height * k
}
if total == 0 { total = frames.count }

/// How dark a frame is: a quick dip to black around each cut, a fade in at the start and out at the end.
func dark(_ i: Int) -> CGFloat {
    var d: CGFloat = 0
    let fadeIn = H > W ? 3 : 12     // a tall clip for TikTok has to grab you from the first frame
    if i < fadeIn { d = max(d, 1 - CGFloat(i) / CGFloat(fadeIn)) }
    if i >= total - 20 { d = max(d, CGFloat(i - (total - 20)) / 19) }
    for c in cuts {
        if i < c && c - i <= 5 { d = max(d, CGFloat(6 - (c - i)) / 6) }
        if i >= c && i - c < 5 { d = max(d, CGFloat(5 - (i - c)) / 6) }
    }
    return d
}

// 1. the pictures, on their own
let silent = FileManager.default.temporaryDirectory.appendingPathComponent("promo_video_\(getpid()).mp4")
try? FileManager.default.removeItem(at: silent)
let writer = try AVAssetWriter(outputURL: silent, fileType: .mp4)
let video = AVAssetWriterInput(mediaType: .video, outputSettings: [
    AVVideoCodecKey: AVVideoCodecType.h264, AVVideoWidthKey: W, AVVideoHeightKey: H,
    AVVideoCompressionPropertiesKey: [AVVideoAverageBitRateKey: 16_000_000, AVVideoProfileLevelKey: AVVideoProfileLevelH264HighAutoLevel],
])
video.expectsMediaDataInRealTime = false
let adaptor = AVAssetWriterInputPixelBufferAdaptor(assetWriterInput: video, sourcePixelBufferAttributes: [
    kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA, kCVPixelBufferWidthKey as String: W, kCVPixelBufferHeightKey as String: H,
])
writer.add(video)
writer.startWriting(); writer.startSession(atSourceTime: .zero)
if writer.status == .failed { print("could not start: \(writer.error?.localizedDescription ?? "?")"); exit(1) }

for (i, name) in frames.enumerated() {
    guard let src = CGImageSourceCreateWithURL(dir.appendingPathComponent(name) as CFURL, nil), let img = CGImageSourceCreateImageAtIndex(src, 0, nil) else { continue }
    var pb: CVPixelBuffer?
    if let pool = adaptor.pixelBufferPool { CVPixelBufferPoolCreatePixelBuffer(nil, pool, &pb) }
    else { CVPixelBufferCreate(nil, W, H, kCVPixelFormatType_32BGRA, nil, &pb) }
    guard let buf = pb else { continue }
    CVPixelBufferLockBaseAddress(buf, [])
    let ctx = CGContext(data: CVPixelBufferGetBaseAddress(buf), width: W, height: H, bitsPerComponent: 8, bytesPerRow: CVPixelBufferGetBytesPerRow(buf),
                        space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)!
    ctx.interpolationQuality = .none
    ctx.draw(img, in: CGRect(x: 0, y: 0, width: W, height: H))
    let d = dark(i)
    if d > 0 { ctx.setFillColor(CGColor(red: 0, green: 0, blue: 0, alpha: d)); ctx.fill(CGRect(x: 0, y: 0, width: W, height: H)) }
    CVPixelBufferUnlockBaseAddress(buf, [])
    while !video.isReadyForMoreMediaData { usleep(1000) }
    adaptor.append(buf, withPresentationTime: CMTime(value: CMTimeValue(i), timescale: fps))
}
video.markAsFinished()
await writer.finishWriting()
if writer.status != .completed { print("failed: \(writer.error?.localizedDescription ?? "?")"); exit(1) }

try? FileManager.default.removeItem(at: out)
let wav = dir.appendingPathComponent("music.wav")
if !FileManager.default.fileExists(atPath: wav.path) {
    try FileManager.default.moveItem(at: silent, to: out)
    print("wrote \(out.path) (no music)"); exit(0)
}

// 2. the music as AAC
let m4a = FileManager.default.temporaryDirectory.appendingPathComponent("promo_music_\(getpid()).m4a")
try? FileManager.default.removeItem(at: m4a)
let toAac = AVAssetExportSession(asset: AVURLAsset(url: wav), presetName: AVAssetExportPresetAppleM4A)!
try await toAac.export(to: m4a, as: .m4a)

// 3. the two together, without touching the pictures again
let mix = AVMutableComposition()
let vAsset = AVURLAsset(url: silent), aAsset = AVURLAsset(url: m4a)
let vTrack = try await vAsset.loadTracks(withMediaType: .video)[0], aTrack = try await aAsset.loadTracks(withMediaType: .audio)[0]
let length = try await vAsset.load(.duration), musicLength = try await aAsset.load(.duration)
try mix.addMutableTrack(withMediaType: .video, preferredTrackID: kCMPersistentTrackID_Invalid)!.insertTimeRange(CMTimeRange(start: .zero, duration: length), of: vTrack, at: .zero)
try mix.addMutableTrack(withMediaType: .audio, preferredTrackID: kCMPersistentTrackID_Invalid)!.insertTimeRange(CMTimeRange(start: .zero, duration: CMTimeMinimum(length, musicLength)), of: aTrack, at: .zero)
let join = AVAssetExportSession(asset: mix, presetName: AVAssetExportPresetPassthrough)!
try await join.export(to: out, as: .mp4)
try? FileManager.default.removeItem(at: silent); try? FileManager.default.removeItem(at: m4a)
print("wrote \(out.path): \(frames.count) frames, \(String(format: "%.1f", Double(frames.count) / Double(fps)))s with music")
