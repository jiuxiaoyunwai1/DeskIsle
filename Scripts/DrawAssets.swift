import AppKit

// Build the bundle's iconset (from Bundle/AppIcon.png when present) and landscape at build time.
// All coordinates use a bottom-left origin.
let root = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
let repoRoot = URL(fileURLWithPath: #filePath).deletingLastPathComponent().deletingLastPathComponent()
let customIconURL = repoRoot.appendingPathComponent("Bundle/AppIcon.png")
let colors = CGColorSpace(name: CGColorSpace.sRGB)!
typealias F = CGFloat

func color(_ hex: Int, _ alpha: F = 1) -> CGColor {
    CGColor(colorSpace: colors, components: [F(hex >> 16) / 255, F((hex >> 8) & 255) / 255, F(hex & 255) / 255, alpha])!
}

func canvas(_ width: Int, _ height: Int) -> CGContext {
    CGContext(data: nil, width: width, height: height, bitsPerComponent: 8, bytesPerRow: 0,
              space: colors, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
}

func gradient(_ c: CGContext, _ shades: [CGColor], _ from: CGPoint, _ to: CGPoint) {
    let g = CGGradient(colorsSpace: colors, colors: shades as CFArray, locations: nil)!
    c.drawLinearGradient(g, start: from, end: to, options: [.drawsBeforeStartLocation, .drawsAfterEndLocation])
}

func box(_ x: F, _ y: F, _ w: F, _ h: F, _ r: F) -> CGPath {
    CGPath(roundedRect: CGRect(x: x, y: y, width: w, height: h), cornerWidth: r, cornerHeight: r, transform: nil)
}

func glass(_ c: CGContext, _ path: CGPath, _ shades: [Int], _ shadow: F, highlight: F = 0.75) {
    let frame = path.boundingBox
    c.saveGState()
    c.setShadow(offset: CGSize(width: 0, height: -shadow * 0.55), blur: shadow, color: color(0x0b2458, 0.38))
    c.addPath(path)
    c.setFillColor(color(shades.last!))
    c.fillPath()
    c.restoreGState()
    c.saveGState()
    c.addPath(path)
    c.clip()
    gradient(c, shades.map { color($0) }, CGPoint(x: frame.midX, y: frame.maxY), CGPoint(x: frame.midX, y: frame.minY))
    c.setLineWidth(9)
    c.addPath(path)
    c.setStrokeColor(color(0xffffff, highlight))
    c.strokePath()
    c.restoreGState()
}

let customMasterIcon: CGImage? = {
    guard let image = NSImage(contentsOf: customIconURL) else { return nil }
    return image.cgImage(forProposedRect: nil, context: nil, hints: nil)
}()

func appIcon(_ size: Int) -> CGImage {
    if let master = customMasterIcon {
        let c = canvas(size, size)
        c.interpolationQuality = .high
        c.draw(master, in: CGRect(x: 0, y: 0, width: size, height: size))
        return c.makeImage()!
    }
    let c = canvas(size, size)
    let scale = F(size) / 1024
    c.scaleBy(x: scale, y: scale)
    glass(c, box(100, 100, 824, 824, 187), [0x80ceff, 0x457eff, 0x4d4ae0], 40, highlight: 0.3)
    glass(c, box(218, 293, 588, 390, 66), [0xafdcff, 0x4283ec], 34)
    for (x, y, angle, top, bottom) in [(260, 549, 0.20, 0xffefab, 0xffa42b), (422, 581, 0.0, 0xb7fff4, 0x1dc4be), (575, 536, -0.16, 0xffd3dd, 0xff757f)] {
        c.saveGState()
        c.translateBy(x: F(x), y: F(y))
        c.rotate(by: angle)
        glass(c, box(0, 0, 182, 182, 46), [top, bottom], 16, highlight: 0.38)
        c.restoreGState()
    }
    let front = CGMutablePath()
    front.move(to: CGPoint(x: 210, y: 578))
    front.addArc(tangent1End: CGPoint(x: 210, y: 644), tangent2End: CGPoint(x: 288, y: 644), radius: 66)
    front.addLine(to: CGPoint(x: 409, y: 644))
    front.addCurve(to: CGPoint(x: 553, y: 574), control1: CGPoint(x: 478, y: 644), control2: CGPoint(x: 480, y: 574))
    front.addArc(tangent1End: CGPoint(x: 814, y: 574), tangent2End: CGPoint(x: 814, y: 500), radius: 60)
    front.addArc(tangent1End: CGPoint(x: 814, y: 262), tangent2End: CGPoint(x: 730, y: 262), radius: 74)
    front.addArc(tangent1End: CGPoint(x: 210, y: 262), tangent2End: CGPoint(x: 210, y: 342), radius: 74)
    front.closeSubpath()
    glass(c, front, [0xffffff, 0xe9f4ff, 0xc5dcff], 32)
    for x: F in [427, 522] {
        for y: F in [339, 434] {
            glass(c, box(x, y, 75, 75, 19), [0x689dfc, 0x4b66e5], 3, highlight: 0.12)
        }
    }
    return c.makeImage()!
}

let iconset = root.appendingPathComponent("AppIcon.iconset")
try FileManager.default.createDirectory(at: iconset, withIntermediateDirectories: true)
for size in [16, 32, 128, 256, 512] {
    for factor in [1, 2] {
        let bitmap = NSBitmapImageRep(cgImage: appIcon(size * factor))
        let filename = "icon_\(size)x\(size)\(factor == 1 ? "" : "@2x").png"
        try bitmap.representation(using: .png, properties: [:])!.write(to: iconset.appendingPathComponent(filename))
    }
}

var seed: UInt64 = 4219
func rand() -> F {
    seed = seed &* 6364136223846793005 &+ 1
    return F(seed >> 32) / F(UInt32.max)
}

func landscape() -> CGImage {
    let c = canvas(1920, 960)
    let sun = CGPoint(x: 1630, y: 628)
    gradient(c, [color(0xffe3c1), color(0xffd5c6), color(0xb5c6ed), color(0x72a6e9)],
             CGPoint(x: 0, y: 363), CGPoint(x: 0, y: 940))
    let glow = CGGradient(colorsSpace: colors, colors: [color(0xffedb7, 0.98), color(0xffc888, 0.36), color(0xffab85, 0)] as CFArray, locations: nil)!
    c.drawRadialGradient(glow, startCenter: sun, startRadius: 38, endCenter: sun, endRadius: 482, options: [])
    c.setFillColor(color(0xfff7da))
    c.fillEllipse(in: CGRect(x: sun.x - 44, y: sun.y - 44, width: 88, height: 88))
    for _ in 0..<82 {
        let x = rand() * 1990
        let y = rand() * 280 + 487
        c.setFillColor(color(0xfff4db, 0.04 + rand() * 0.19))
        c.fillEllipse(in: CGRect(x: x - 128, y: y, width: 35 + rand() * 258, height: 1 + rand() * 4))
    }
    // Midpoint displacement breaks up the ridges at several different scales.
    func ridge(_ heights: [F], _ roughness: F, _ top: Int, _ base: Int, _ coast: F, _ treeSize: F = 0) {
        var points = heights
        var amplitude = roughness
        for _ in 0..<7 {
            var next = [points[0]]
            for i in 1..<points.count {
                next.append((points[i-1] + points[i]) / 2 + (rand() - 0.5) * amplitude)
                next.append(points[i])
            }
            points = next
            amplitude *= 0.61
        }
        let path = CGMutablePath()
        path.move(to: CGPoint(x: 0, y: coast))
        for (i, y) in points.enumerated() {
            let x = 1920 * F(i) / F(points.count - 1)
            path.addLine(to: CGPoint(x: x, y: y))
            if treeSize > 0, rand() < 0.27, y > coast + 3 {
                let h = (0.15 + rand() * 0.85) * treeSize
                let w = h * 0.145
                path.addLine(to: CGPoint(x: x - w, y: y + h * 0.1))
                path.addLine(to: CGPoint(x: x - w * 0.4, y: y + h * 0.44))
                path.addLine(to: CGPoint(x: x - w * 0.73, y: y + h * 0.37))
                path.addLine(to: CGPoint(x: x, y: y + h))
                path.addLine(to: CGPoint(x: x + w * 0.73, y: y + h * 0.37))
                path.addLine(to: CGPoint(x: x + w * 0.4, y: y + h * 0.44))
                path.addLine(to: CGPoint(x: x + w, y: y + h * 0.1))
                path.addLine(to: CGPoint(x: x, y: y))
            }
        }
        path.addLine(to: CGPoint(x: 1920, y: coast))
        path.closeSubpath()
        c.saveGState()
        c.clip(to: CGRect(x: 0, y: coast, width: 1920, height: 960))
        c.addPath(path)
        c.clip()
        gradient(c, [color(base), color(top)], CGPoint(x: 0, y: coast), CGPoint(x: 0, y: heights.max()!))
        c.restoreGState()
    }
    ridge([535, 608, 520, 584, 655, 576, 531, 455, 420, 504, 461, 540, 588], 105, 0xaa9fc8, 0xf0c2bf, 361)
    ridge([595, 507, 486, 426, 481, 503, 473, 435, 481, 441, 397, 463, 510], 63, 0x7f87c0, 0xcab7d5, 360)
    ridge([470, 432, 470, 386, 342, 343, 343, 336, 390, 378, 414, 404, 491], 48, 0x546cac, 0x979dce, 350, 12)
    c.saveGState()
    c.clip(to: CGRect(x: 0, y: 0, width: 1920, height: 351))
    gradient(c, [color(0x567fc1), color(0x98bde6), color(0xffddd5)], .zero, CGPoint(x: 0, y: 356))
    c.restoreGState()
    for _ in 0..<2100 {
        let y = rand() * 352
        let x = rand() * 1920
        let bright = abs(x - sun.x) < (0.25 + rand()) * (380 - y) * 0.55
        c.setFillColor(bright ? color(0xffeed2, rand() * 0.9) : color(rand() > 0.5 ? 0x5171b1 : 0xffe6e2, rand() * 0.42))
        c.fill(CGRect(x: x, y: y, width: 4 + rand() * 70, height: rand() * 2 + 0.4))
    }
    ridge([445, 365, 310, 311, 198, 176, 205, 202, 218, 217, 310, 372, 403], 47, 0x374d91, 0x5f79b2, 285, 32)
    ridge([374, 286, 238, 184, 135, 140, 138, 141, 151, 157, 165, 236, 319], 48, 0x253c79, 0x415b94, 194, 54)
    ridge([180, 132, 68, -36, -88, -50, -75, -24, -40, -50, 20, 71, 245], 78, 0x15285c, 0x223978, 0, 127)
    let bytes = c.data!.assumingMemoryBound(to: UInt8.self)
    for p in stride(from: 0, to: 1920 * 960 * 4, by: 4) {
        let noise = Int(rand() * 6) - 3
        for channel in 0..<3 { bytes[p + channel] = UInt8(clamping: Int(bytes[p + channel]) + noise) }
    }
    return c.makeImage()!
}

let scene = NSBitmapImageRep(cgImage: landscape())
try scene.representation(using: .jpeg, properties: [.compressionFactor: 0.91])!.write(to: root.appendingPathComponent("Lake.jpg"))
