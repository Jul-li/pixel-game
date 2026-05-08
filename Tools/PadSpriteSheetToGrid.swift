import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

guard CommandLine.arguments.count >= 3 else {
    fatalError("Usage: PadSpriteSheetToGrid <input.png> <output.png> [columns=4] [rows=4]")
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
let paddedWidth = ((width + columns - 1) / columns) * columns
let paddedHeight = ((height + rows - 1) / rows) * rows
let bytesPerPixel = 4
let sourceBytesPerRow = width * bytesPerPixel
let outputBytesPerRow = paddedWidth * bytesPerPixel
let colorSpace = CGColorSpaceCreateDeviceRGB()
let bitmapInfo = CGImageAlphaInfo.premultipliedLast.rawValue

var sourcePixels = [UInt8](repeating: 0, count: height * sourceBytesPerRow)
sourcePixels.withUnsafeMutableBytes { buffer in
    guard let context = CGContext(
        data: buffer.baseAddress,
        width: width,
        height: height,
        bitsPerComponent: 8,
        bytesPerRow: sourceBytesPerRow,
        space: colorSpace,
        bitmapInfo: bitmapInfo
    ) else {
        fatalError("Could not create source context")
    }

    context.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
}

var outputPixels = [UInt8](repeating: 0, count: paddedHeight * outputBytesPerRow)
let yOffset = paddedHeight - height

for y in 0..<height {
    let sourceStart = y * sourceBytesPerRow
    let outputStart = (y + yOffset) * outputBytesPerRow
    outputPixels[outputStart..<(outputStart + sourceBytesPerRow)] = sourcePixels[sourceStart..<(sourceStart + sourceBytesPerRow)]
}

let outputImage = outputPixels.withUnsafeMutableBytes { buffer -> CGImage? in
    guard let context = CGContext(
        data: buffer.baseAddress,
        width: paddedWidth,
        height: paddedHeight,
        bitsPerComponent: 8,
        bytesPerRow: outputBytesPerRow,
        space: colorSpace,
        bitmapInfo: bitmapInfo
    ) else {
        return nil
    }

    return context.makeImage()
}

try? FileManager.default.createDirectory(
    at: outputURL.deletingLastPathComponent(),
    withIntermediateDirectories: true
)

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

print("Wrote \(outputPath) \(width)x\(height) -> \(paddedWidth)x\(paddedHeight), cell \(paddedWidth / columns)x\(paddedHeight / rows)")
