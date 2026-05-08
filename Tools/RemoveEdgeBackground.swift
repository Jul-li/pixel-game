import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

guard CommandLine.arguments.count >= 3 else {
    fatalError("Usage: RemoveEdgeBackground <input.png> <output.png> [tolerance]")
}

let inputURL = URL(fileURLWithPath: CommandLine.arguments[1])
let outputURL = URL(fileURLWithPath: CommandLine.arguments[2])
let tolerance = CommandLine.arguments.count >= 4
    ? max(0, min(1, Double(CommandLine.arguments[3]) ?? 0.16))
    : 0.16
let toleranceSquared = tolerance * tolerance * 3

guard
    let source = CGImageSourceCreateWithURL(inputURL as CFURL, nil),
    let image = CGImageSourceCreateImageAtIndex(source, 0, nil)
else {
    fatalError("Could not read \(inputURL.path)")
}

let width = image.width
let height = image.height
let bytesPerPixel = 4
let bytesPerRow = width * bytesPerPixel
var pixels = [UInt8](repeating: 0, count: height * bytesPerRow)
let colorSpace = CGColorSpaceCreateDeviceRGB()
let bitmapInfo = CGImageAlphaInfo.premultipliedLast.rawValue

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

struct Accumulator {
    var red = 0
    var green = 0
    var blue = 0
    var count = 0

    mutating func add(red: UInt8, green: UInt8, blue: UInt8) {
        self.red += Int(red)
        self.green += Int(green)
        self.blue += Int(blue)
        self.count += 1
    }

    var average: (red: UInt8, green: UInt8, blue: UInt8) {
        guard count > 0 else { return (0, 0, 0) }
        return (UInt8(red / count), UInt8(green / count), UInt8(blue / count))
    }
}

func pixelIndex(x: Int, y: Int) -> Int {
    (y * width + x) * bytesPerPixel
}

func addSample(_ buckets: inout [Int: Accumulator], x: Int, y: Int) {
    let index = pixelIndex(x: x, y: y)
    let alpha = pixels[index + 3]
    guard alpha > 8 else { return }

    let red = pixels[index]
    let green = pixels[index + 1]
    let blue = pixels[index + 2]
    let key = (Int(red) / 16) << 8 | (Int(green) / 16) << 4 | (Int(blue) / 16)
    var bucket = buckets[key] ?? Accumulator()
    bucket.add(red: red, green: green, blue: blue)
    buckets[key] = bucket
}

var buckets: [Int: Accumulator] = [:]
let step = max(1, min(width, height) / 48)

for x in stride(from: 0, to: width, by: step) {
    addSample(&buckets, x: x, y: 0)
    addSample(&buckets, x: x, y: height - 1)
}

for y in stride(from: 0, to: height, by: step) {
    addSample(&buckets, x: 0, y: y)
    addSample(&buckets, x: width - 1, y: y)
}

let rankedBuckets = buckets.values.sorted { $0.count > $1.count }
let minimumCount = rankedBuckets.first.map { max(2, Int(Double($0.count) * 0.25)) } ?? 0
var backgroundSamples: [(red: UInt8, green: UInt8, blue: UInt8)] = []

for bucket in rankedBuckets {
    if backgroundSamples.count >= 4 || bucket.count < minimumCount {
        break
    }

    let average = bucket.average
    if average.green > 120 && Int(average.green) - max(Int(average.red), Int(average.blue)) > 40 {
        backgroundSamples.append(average)
    }
}

if backgroundSamples.isEmpty {
    for bucket in rankedBuckets {
        if backgroundSamples.count >= 4 || bucket.count < minimumCount {
            break
        }

        backgroundSamples.append(bucket.average)
    }
}

if backgroundSamples.isEmpty {
    backgroundSamples.append((0, 255, 0))
}

func isCloseToBackground(x: Int, y: Int) -> Bool {
    let index = pixelIndex(x: x, y: y)
    if pixels[index + 3] <= 8 {
        return true
    }

    let red = Double(pixels[index]) / 255
    let green = Double(pixels[index + 1]) / 255
    let blue = Double(pixels[index + 2]) / 255

    for sample in backgroundSamples {
        let redDiff = red - Double(sample.red) / 255
        let greenDiff = green - Double(sample.green) / 255
        let blueDiff = blue - Double(sample.blue) / 255
        let distanceSquared = redDiff * redDiff + greenDiff * greenDiff + blueDiff * blueDiff
        if distanceSquared <= toleranceSquared {
            return true
        }
    }

    return false
}

var backgroundMask = [Bool](repeating: false, count: width * height)
var queue: [(x: Int, y: Int)] = []
var head = 0

func enqueueIfBackground(x: Int, y: Int) {
    let maskIndex = y * width + x
    guard !backgroundMask[maskIndex], isCloseToBackground(x: x, y: y) else {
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

    if current.x > 0 {
        enqueueIfBackground(x: current.x - 1, y: current.y)
    }

    if current.x < width - 1 {
        enqueueIfBackground(x: current.x + 1, y: current.y)
    }

    if current.y > 0 {
        enqueueIfBackground(x: current.x, y: current.y - 1)
    }

    if current.y < height - 1 {
        enqueueIfBackground(x: current.x, y: current.y + 1)
    }
}

func hasBackgroundNeighbor(x: Int, y: Int) -> Bool {
    for offsetY in -1...1 {
        let sampleY = y + offsetY
        guard sampleY >= 0 && sampleY < height else { continue }

        for offsetX in -1...1 {
            let sampleX = x + offsetX
            guard sampleX >= 0 && sampleX < width else { continue }

            if backgroundMask[sampleY * width + sampleX] {
                return true
            }
        }
    }

    return false
}

func greenScreenSpillStrength(index: Int) -> Int {
    let red = Int(pixels[index])
    let green = Int(pixels[index + 1])
    let blue = Int(pixels[index + 2])
    return green - max(red, blue)
}

func isStrongGreenScreenPixel(index: Int) -> Bool {
    let red = Int(pixels[index])
    let green = Int(pixels[index + 1])
    let blue = Int(pixels[index + 2])
    return green > 150 && green - max(red, blue) > 60
}

for y in 0..<height {
    for x in 0..<width {
        let maskIndex = y * width + x
        let index = pixelIndex(x: x, y: y)
        let spillStrength = greenScreenSpillStrength(index: index)

        if backgroundMask[maskIndex] || isCloseToBackground(x: x, y: y) || isStrongGreenScreenPixel(index: index) {
            pixels[index + 3] = 0
        }

        if pixels[index + 3] > 0 && hasBackgroundNeighbor(x: x, y: y) && spillStrength > 14 {
            pixels[index + 1] = UInt8(max(Int(pixels[index]), Int(pixels[index + 2])))
        }
    }
}

let outputImage = pixels.withUnsafeMutableBytes { buffer -> CGImage? in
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
    fatalError("Could not create output image")
}

CGImageDestinationAddImage(destination, finalImage, nil)
guard CGImageDestinationFinalize(destination) else {
    fatalError("Could not write \(outputURL.path)")
}

print("Wrote \(outputURL.path)")
