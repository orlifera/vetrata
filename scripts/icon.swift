// Draws the app icon: swift scripts/icon.swift   (writes Resources/icon.icns and site/icon.png)
import AppKit

func draw(_ px: Int) -> Data {
    let r = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: px, pixelsHigh: px, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState(); NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: r)
    let t = NSAffineTransform(); t.scale(by: CGFloat(px) / 1024); t.concat()
    func c(_ v: Int) -> NSColor { NSColor(srgbRed: CGFloat(v >> 16) / 255, green: CGFloat(v >> 8 & 255) / 255, blue: CGFloat(v & 255) / 255, alpha: 1) }
    let tile = NSRect(x: 100, y: 100, width: 824, height: 824)
    NSBezierPath(roundedRect: tile, xRadius: 186, yRadius: 186).addClip(); c(0x141a2b).setFill(); tile.fill()
    // Panes of coloured glass, held by dark lead.
    let panes: [(Int, Int, [(CGFloat, CGFloat)])] = [
        (0x4fb3e8, 0x1e6fb8, [(100, 924), (430, 924), (350, 610), (100, 540)]), (0xffd27a, 0xe8973a, [(430, 924), (924, 924), (924, 700), (640, 560), (350, 610)]),
        (0x3f9d86, 0x1c6458, [(100, 540), (350, 610), (420, 330), (100, 250)]), (0xf08a6c, 0xc2412f, [(350, 610), (640, 560), (700, 270), (420, 330)]),
        (0x8d7fe0, 0x4d3fa8, [(640, 560), (924, 700), (924, 330), (700, 270)]), (0x2f7fd0, 0x173f86, [(100, 250), (420, 330), (480, 100), (100, 100)]), (0xf3b3c4, 0xc4617f, [(420, 330), (700, 270), (924, 330), (924, 100), (480, 100)])]
    for (a, b, pts) in panes {
        let p = NSBezierPath(); p.move(to: NSPoint(x: pts[0].0, y: pts[0].1)); pts.dropFirst().forEach { p.line(to: NSPoint(x: $0.0, y: $0.1)) }; p.close()
        NSGradient(starting: c(a), ending: c(b))!.draw(in: p, angle: -65); c(0x141a2b).setStroke(); p.lineWidth = 26; p.lineJoinStyle = .round; p.stroke()
    }
    NSGraphicsContext.restoreGraphicsState(); return r.representation(using: .png, properties: [:])!
}
let set = FileManager.default.temporaryDirectory.appendingPathComponent("vetrata.iconset"); try? FileManager.default.removeItem(at: set); try! FileManager.default.createDirectory(at: set, withIntermediateDirectories: true)
for s in [16, 32, 128, 256, 512] { try! draw(s).write(to: set.appendingPathComponent("icon_\(s)x\(s).png")); try! draw(s * 2).write(to: set.appendingPathComponent("icon_\(s)x\(s)@2x.png")) }
let p = Process(); p.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil"); p.arguments = ["-c", "icns", set.path, "-o", "Resources/icon.icns"]; try! p.run(); p.waitUntilExit()
try! draw(256).write(to: URL(fileURLWithPath: "site/icon.png"))
