import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

guard CommandLine.arguments.count >= 3 else {
    fatalError("Usage: NormalizeSpriteSheetAnchors <input.png> <output.png> [columns=4] [rows=4]")
}

let inputPath = CommandLine.arguments[1]
let outputPath = CommandLine.arguments[2]
let columns = CommandLine.arguments.count >= 4 ? max(1, Int(CommandLine.arguments[3]) ?? 4) : 4
let rows = CommandLine.arguments.count >= 5 ? max(1, Int(CommandLine.arguments[4]) ?? 4) : 4

let inputURL = URL(fileURLWithPath: inputPath)
let outputURL = URL(fileURLWithPath: outputPath)

guard
    let source = CGImageSourceCreateWithURL(inputURL as CFURL, nil),
    let image = CGImageSourceCreateImageAtIndex(source, 0, nil)
else {
    fatalError("Could not read \(inputPath)")
}

let width = image.width
let height = image.height
guard width % columns == 0, height % rows == 0 else {
    fatalError("Image size \(width)x\(height) is not divisible by \(columns)x\(rows)")
}

let cellWidth = width / columns
let cellHeight = height / rows
let bytesPerPixel = 4
let bytesPerRow = width * bytesPerPixel
let colorSpace = CGColorSpaceCreateDeviceRGB()
let bitmapInfo = CGImageAlphaInfo.premultipliedLast.rawValue

struct FrameMetrics {
    let index: Int
    let minX: Int
    let minY: Int
    let maxX: Int
    let maxY: Int
    let anchorX: Int
    let anchorY: Int
}

var pixels = [UInt8](repeating: 0, count: height * bytesPerRow)
pixels.withUnsafeMutableBytes { buffer in
    guard let context = CGContext(
        data: buffer.baseAddress,
        width: width,
        height: height,
        bitsPerComponent: 8,
        bytesPerRow: bytesPerRow,
        space: colorSpace,
        bitmapInfo: bitmapInfo
    ) else {
        fatalError("Could not create bitmap context")
    }

    context.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
}

func pixelIndex(x: Int, y: Int) -> Int {
    (y * width + x) * bytesPerPixel
}

func hasAlpha(x: Int, y: Int) -> Bool {
    pixels[pixelIndex(x: x, y: y) + 3] > 8
}

func isBrightMagicPixel(x: Int, y: Int) -> Bool {
    let index = pixelIndex(x: x, y: y)
    let red = Int(pixels[index])
    let green = Int(pixels[index + 1])
    let blue = Int(pixels[index + 2])
    let alpha = Int(pixels[index + 3])
    guard alpha > 8 else { return false }

    let isCyanGlow = blue > 135 && green > 90 && blue - red > 45
    let isWhiteSpark = red > 185 && green > 185 && blue > 185
    return isCyanGlow || isWhiteSpark
}

func collectMetrics(frameIndex: Int) -> FrameMetrics? {
    let column = frameIndex % columns
    let row = frameIndex / columns
    let originX = column * cellWidth
    let originY = row * cellHeight
    var minX = cellWidth
    var minY = cellHeight
    var maxX = -1
    var maxY = -1

    for localY in 0..<cellHeight {
        for localX in 0..<cellWidth {
            let x = originX + localX
            let y = originY + localY
            guard hasAlpha(x: x, y: y), !isBrightMagicPixel(x: x, y: y) else {
                continue
            }

            minX = min(minX, localX)
            minY = min(minY, localY)
            maxX = max(maxX, localX)
            maxY = max(maxY, localY)
        }
    }

    if maxX < minX || maxY < minY {
        for localY in 0..<cellHeight {
            for localX in 0..<cellWidth {
                let x = originX + localX
                let y = originY + localY
                guard hasAlpha(x: x, y: y) else {
                    continue
                }

                minX = min(minX, localX)
                minY = min(minY, localY)
                maxX = max(maxX, localX)
                maxY = max(maxY, localY)
            }
        }
    }

    guard maxX >= minX, maxY >= minY else {
        return nil
    }

    let supportStartY = max(minY, maxY - max(18, (maxY - minY + 1) / 6))
    var supportXs: [Int] = []
    var supportMaxY = maxY

    for localY in supportStartY...maxY {
        for localX in minX...maxX {
            let x = originX + localX
            let y = originY + localY
            guard hasAlpha(x: x, y: y), !isBrightMagicPixel(x: x, y: y) else {
                continue
            }

            supportXs.append(localX)
            supportMaxY = max(supportMaxY, localY)
        }
    }

    supportXs.sort()
    let anchorX = supportXs.isEmpty
        ? (minX + maxX) / 2
        : supportXs[supportXs.count / 2]

    return FrameMetrics(
        index: frameIndex,
        minX: minX,
        minY: minY,
        maxX: maxX,
        maxY: maxY,
        anchorX: anchorX,
        anchorY: supportMaxY
    )
}

let frameCount = columns * rows
let metrics = (0..<frameCount).compactMap { collectMetrics(frameIndex: $0) }
guard metrics.count == frameCount else {
    fatalError("Could not detect all \(frameCount) frames")
}

let sortedAnchorXs = metrics.map(\.anchorX).sorted()
let desiredAnchorX = sortedAnchorXs[sortedAnchorXs.count / 2]
let desiredAnchorY = metrics.map(\.anchorY).max() ?? (cellHeight - 1)

var shifts: [(dx: Int, dy: Int)] = []
for metric in metrics {
    var dx = desiredAnchorX - metric.anchorX
    var dy = desiredAnchorY - metric.anchorY

    if metric.minX + dx < 0 {
        dx = -metric.minX
    }
    if metric.maxX + dx >= cellWidth {
        dx = cellWidth - 1 - metric.maxX
    }
    if metric.minY + dy < 0 {
        dy = -metric.minY
    }
    if metric.maxY + dy >= cellHeight {
        dy = cellHeight - 1 - metric.maxY
    }

    shifts.append((dx, dy))
}

var outputPixels = [UInt8](repeating: 0, count: pixels.count)

for frameIndex in 0..<frameCount {
    let column = frameIndex % columns
    let row = frameIndex / columns
    let originX = column * cellWidth
    let originY = row * cellHeight
    let shift = shifts[frameIndex]

    for localY in 0..<cellHeight {
        for localX in 0..<cellWidth {
            let targetX = localX + shift.dx
            let targetY = localY + shift.dy
            guard targetX >= 0, targetX < cellWidth, targetY >= 0, targetY < cellHeight else {
                continue
            }

            let sourceIndex = pixelIndex(x: originX + localX, y: originY + localY)
            guard pixels[sourceIndex + 3] > 0 else {
                continue
            }

            let targetIndex = pixelIndex(x: originX + targetX, y: originY + targetY)
            outputPixels[targetIndex] = pixels[sourceIndex]
            outputPixels[targetIndex + 1] = pixels[sourceIndex + 1]
            outputPixels[targetIndex + 2] = pixels[sourceIndex + 2]
            outputPixels[targetIndex + 3] = pixels[sourceIndex + 3]
        }
    }
}

try? FileManager.default.createDirectory(
    at: outputURL.deletingLastPathComponent(),
    withIntermediateDirectories: true
)

let outputImage = outputPixels.withUnsafeMutableBytes { buffer -> CGImage? in
    guard let context = CGContext(
        data: buffer.baseAddress,
        width: width,
        height: height,
        bitsPerComponent: 8,
        bytesPerRow: bytesPerRow,
        space: colorSpace,
        bitmapInfo: bitmapInfo
    ) else {
        return nil
    }

    return context.makeImage()
}

guard
    let finalImage = outputImage,
    let destination = CGImageDestinationCreateWithURL(
        outputURL as CFURL,
        UTType.png.identifier as CFString,
        1,
        nil
    )
else {
    fatalError("Could not create output image at \(outputPath)")
}

CGImageDestinationAddImage(destination, finalImage, nil)
guard CGImageDestinationFinalize(destination) else {
    fatalError("Could not write \(outputPath)")
}

print("Wrote \(outputPath)")
print("target anchor \(desiredAnchorX),\(desiredAnchorY), cell \(cellWidth)x\(cellHeight)")
for metric in metrics {
    let shift = shifts[metric.index]
    print("frame \(metric.index): anchor \(metric.anchorX),\(metric.anchorY), shift \(shift.dx),\(shift.dy)")
}
