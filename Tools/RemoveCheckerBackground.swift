import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

guard CommandLine.arguments.count >= 3 else {
    fatalError("Usage: RemoveCheckerBackground <input.png> <output.png> [crop=true|false] [padding=8]")
}

let inputPath = CommandLine.arguments[1]
let outputPath = CommandLine.arguments[2]
let shouldCrop = CommandLine.arguments.count >= 4 ? CommandLine.arguments[3].lowercased() != "false" : false
let padding = CommandLine.arguments.count >= 5 ? max(0, Int(CommandLine.arguments[4]) ?? 8) : 8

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
let bytesPerPixel = 4
let bytesPerRow = width * bytesPerPixel
let colorSpace = CGColorSpaceCreateDeviceRGB()
let bitmapInfo = CGImageAlphaInfo.premultipliedLast.rawValue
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

func index(x: Int, y: Int, imageWidth: Int = width) -> Int {
    (y * imageWidth + x) * bytesPerPixel
}

func isCheckerBackground(x: Int, y: Int) -> Bool {
    let pixelIndex = index(x: x, y: y)
    let red = Int(pixels[pixelIndex])
    let green = Int(pixels[pixelIndex + 1])
    let blue = Int(pixels[pixelIndex + 2])
    let maxChannel = max(red, max(green, blue))
    let minChannel = min(red, min(green, blue))

    return maxChannel - minChannel <= 24 && minChannel >= 205
}

var backgroundMask = [Bool](repeating: false, count: width * height)
var queue: [(x: Int, y: Int)] = []
var head = 0

func enqueueIfBackground(x: Int, y: Int) {
    let maskIndex = y * width + x
    guard !backgroundMask[maskIndex], isCheckerBackground(x: x, y: y) else {
        return
    }

    backgroundMask[maskIndex] = true
    queue.append((x, y))
}

for x in 0..<width {
    enqueueIfBackground(x: x, y: 0)
    enqueueIfBackground(x: x, y: height - 1)
}

if height > 2 {
    for y in 1..<(height - 1) {
        enqueueIfBackground(x: 0, y: y)
        enqueueIfBackground(x: width - 1, y: y)
    }
}

while head < queue.count {
    let current = queue[head]
    head += 1

    if current.x > 0 { enqueueIfBackground(x: current.x - 1, y: current.y) }
    if current.x < width - 1 { enqueueIfBackground(x: current.x + 1, y: current.y) }
    if current.y > 0 { enqueueIfBackground(x: current.x, y: current.y - 1) }
    if current.y < height - 1 { enqueueIfBackground(x: current.x, y: current.y + 1) }
}

for y in 0..<height {
    for x in 0..<width where backgroundMask[y * width + x] {
        pixels[index(x: x, y: y) + 3] = 0
    }
}

var outputWidth = width
var outputHeight = height
var outputPixels = pixels

if shouldCrop {
    var minX = width
    var minY = height
    var maxX = -1
    var maxY = -1

    for y in 0..<height {
        for x in 0..<width {
            if pixels[index(x: x, y: y) + 3] > 8 {
                minX = min(minX, x)
                minY = min(minY, y)
                maxX = max(maxX, x)
                maxY = max(maxY, y)
            }
        }
    }

    if maxX >= minX && maxY >= minY {
        minX = max(0, minX - padding)
        minY = max(0, minY - padding)
        maxX = min(width - 1, maxX + padding)
        maxY = min(height - 1, maxY + padding)
        outputWidth = maxX - minX + 1
        outputHeight = maxY - minY + 1
        outputPixels = [UInt8](repeating: 0, count: outputWidth * outputHeight * bytesPerPixel)

        for y in 0..<outputHeight {
            for x in 0..<outputWidth {
                let sourceIndex = index(x: minX + x, y: minY + y)
                let outputIndex = index(x: x, y: y, imageWidth: outputWidth)
                outputPixels[outputIndex] = pixels[sourceIndex]
                outputPixels[outputIndex + 1] = pixels[sourceIndex + 1]
                outputPixels[outputIndex + 2] = pixels[sourceIndex + 2]
                outputPixels[outputIndex + 3] = pixels[sourceIndex + 3]
            }
        }
    }
}

try? FileManager.default.createDirectory(
    at: outputURL.deletingLastPathComponent(),
    withIntermediateDirectories: true
)

let outputBytesPerRow = outputWidth * bytesPerPixel
let outputImage = outputPixels.withUnsafeMutableBytes { buffer -> CGImage? in
    guard let context = CGContext(
        data: buffer.baseAddress,
        width: outputWidth,
        height: outputHeight,
        bitsPerComponent: 8,
        bytesPerRow: outputBytesPerRow,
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

print("Wrote \(outputPath) \(width)x\(height) -> \(outputWidth)x\(outputHeight)")
