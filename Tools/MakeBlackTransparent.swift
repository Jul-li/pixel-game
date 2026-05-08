import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

guard CommandLine.arguments.count == 3 else {
    fatalError("Usage: MakeBlackTransparent <input.png> <output.png>")
}

let inputURL = URL(fileURLWithPath: CommandLine.arguments[1])
let outputURL = URL(fileURLWithPath: CommandLine.arguments[2])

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

for index in stride(from: 0, to: pixels.count, by: bytesPerPixel) {
    let red = pixels[index]
    let green = pixels[index + 1]
    let blue = pixels[index + 2]
    let maxChannel = max(red, max(green, blue))
    let minChannel = min(red, min(green, blue))
    let isNearGray = maxChannel - minChannel <= 10
    let isBlackBackground = red <= 8 && green <= 8 && blue <= 8
    let isCheckerBackground = isNearGray && red >= 205 && green >= 205 && blue >= 205

    if isBlackBackground || isCheckerBackground {
        pixels[index + 3] = 0
    } else {
        pixels[index + 3] = 255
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
