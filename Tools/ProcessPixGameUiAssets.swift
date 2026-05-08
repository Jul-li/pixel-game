import CoreGraphics
import Foundation
import ImageIO
import UniformTypeIdentifiers

struct ImageBuffer {
    let width: Int
    let height: Int
    var pixels: [UInt8]

    var bytesPerPixel: Int { 4 }
    var bytesPerRow: Int { width * bytesPerPixel }

    func index(x: Int, y: Int) -> Int {
        (y * width + x) * bytesPerPixel
    }
}

enum BackgroundMode {
    case checker
    case black
}

let tasks: [(input: String, output: String, mode: BackgroundMode, removeLargeBlackHoles: Bool, border: (left: Int, bottom: Int, right: Int, top: Int)?)] = [
    (
        "pix game绿幕/ChatGPT Image 2026年5月7日 09_30_17.png",
        "pix game png/pixgame_头像框.png",
        .checker,
        false,
        nil
    ),
    (
        "pix game绿幕/ChatGPT Image 2026年5月7日 09_30_22.png",
        "pix game png/pixgame_血条.png",
        .black,
        false,
        (left: 96, bottom: 24, right: 96, top: 24)
    ),
    (
        "pix game绿幕/ChatGPT Image 2026年5月7日 09_30_25.png",
        "pix game png/pixgame_蓝条.png",
        .black,
        false,
        (left: 96, bottom: 24, right: 96, top: 24)
    ),
    (
        "pix game绿幕/ChatGPT Image 2026年5月7日 09_30_30.png",
        "pix game png/pixgame_状态条.png",
        .checker,
        false,
        nil
    ),
]

func loadImage(path: String) -> ImageBuffer {
    let url = URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent(path)
    guard
        let source = CGImageSourceCreateWithURL(url as CFURL, nil),
        let image = CGImageSourceCreateImageAtIndex(source, 0, nil)
    else {
        fatalError("Could not read \(path)")
    }

    let width = image.width
    let height = image.height
    let bytesPerPixel = 4
    let bytesPerRow = width * bytesPerPixel
    var pixels = [UInt8](repeating: 0, count: height * bytesPerRow)
    let colorSpace = CGColorSpaceCreateDeviceRGB()

    pixels.withUnsafeMutableBytes { buffer in
        guard let context = CGContext(
            data: buffer.baseAddress,
            width: width,
            height: height,
            bitsPerComponent: 8,
            bytesPerRow: bytesPerRow,
            space: colorSpace,
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
        ) else {
            fatalError("Could not create bitmap context")
        }

        context.draw(image, in: CGRect(x: 0, y: 0, width: width, height: height))
    }

    return ImageBuffer(width: width, height: height, pixels: pixels)
}

func saveImage(_ image: ImageBuffer, path: String) {
    let url = URL(fileURLWithPath: FileManager.default.currentDirectoryPath).appendingPathComponent(path)
    try? FileManager.default.createDirectory(at: url.deletingLastPathComponent(), withIntermediateDirectories: true)

    var pixels = image.pixels
    let colorSpace = CGColorSpaceCreateDeviceRGB()
    let outputImage = pixels.withUnsafeMutableBytes { buffer -> CGImage? in
        guard let context = CGContext(
            data: buffer.baseAddress,
            width: image.width,
            height: image.height,
            bitsPerComponent: 8,
            bytesPerRow: image.bytesPerRow,
            space: colorSpace,
            bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue
        ) else {
            return nil
        }

        return context.makeImage()
    }

    guard
        let finalImage = outputImage,
        let destination = CGImageDestinationCreateWithURL(url as CFURL, UTType.png.identifier as CFString, 1, nil)
    else {
        fatalError("Could not create output image at \(path)")
    }

    CGImageDestinationAddImage(destination, finalImage, nil)
    guard CGImageDestinationFinalize(destination) else {
        fatalError("Could not write \(path)")
    }
}

func isNearCheckerBackground(_ image: ImageBuffer, x: Int, y: Int) -> Bool {
    let index = image.index(x: x, y: y)
    let red = Int(image.pixels[index])
    let green = Int(image.pixels[index + 1])
    let blue = Int(image.pixels[index + 2])
    let maxChannel = max(red, max(green, blue))
    let minChannel = min(red, min(green, blue))
    return maxChannel - minChannel <= 18 && minChannel >= 218
}

func isNearBlackBackground(_ image: ImageBuffer, x: Int, y: Int) -> Bool {
    let index = image.index(x: x, y: y)
    let red = Int(image.pixels[index])
    let green = Int(image.pixels[index + 1])
    let blue = Int(image.pixels[index + 2])
    let maxChannel = max(red, max(green, blue))
    return maxChannel <= 22
}

func removeConnectedBackground(from image: inout ImageBuffer, mode: BackgroundMode) {
    var mask = [Bool](repeating: false, count: image.width * image.height)
    var queue: [(x: Int, y: Int)] = []
    var head = 0

    func matchesBackground(x: Int, y: Int) -> Bool {
        let index = image.index(x: x, y: y)
        if image.pixels[index + 3] <= 8 {
            return true
        }

        switch mode {
        case .checker:
            return isNearCheckerBackground(image, x: x, y: y)
        case .black:
            return isNearBlackBackground(image, x: x, y: y)
        }
    }

    func enqueue(x: Int, y: Int) {
        let maskIndex = y * image.width + x
        guard !mask[maskIndex], matchesBackground(x: x, y: y) else {
            return
        }

        mask[maskIndex] = true
        queue.append((x, y))
    }

    for x in 0..<image.width {
        enqueue(x: x, y: 0)
        enqueue(x: x, y: image.height - 1)
    }

    if image.height > 2 {
        for y in 1..<(image.height - 1) {
            enqueue(x: 0, y: y)
            enqueue(x: image.width - 1, y: y)
        }
    }

    while head < queue.count {
        let current = queue[head]
        head += 1

        if current.x > 0 { enqueue(x: current.x - 1, y: current.y) }
        if current.x < image.width - 1 { enqueue(x: current.x + 1, y: current.y) }
        if current.y > 0 { enqueue(x: current.x, y: current.y - 1) }
        if current.y < image.height - 1 { enqueue(x: current.x, y: current.y + 1) }
    }

    for y in 0..<image.height {
        for x in 0..<image.width {
            if mask[y * image.width + x] {
                image.pixels[image.index(x: x, y: y) + 3] = 0
            }
        }
    }
}

func removeLargeBlackHoles(from image: inout ImageBuffer) {
    var visited = [Bool](repeating: false, count: image.width * image.height)

    for startY in 0..<image.height {
        for startX in 0..<image.width {
            let startMaskIndex = startY * image.width + startX
            guard !visited[startMaskIndex], isNearBlackBackground(image, x: startX, y: startY) else {
                continue
            }

            var component: [(x: Int, y: Int)] = []
            var queue: [(x: Int, y: Int)] = [(startX, startY)]
            var head = 0
            visited[startMaskIndex] = true
            var minX = startX
            var maxX = startX
            var minY = startY
            var maxY = startY

            while head < queue.count {
                let current = queue[head]
                head += 1
                component.append(current)
                minX = min(minX, current.x)
                maxX = max(maxX, current.x)
                minY = min(minY, current.y)
                maxY = max(maxY, current.y)

                let neighbors = [
                    (current.x - 1, current.y),
                    (current.x + 1, current.y),
                    (current.x, current.y - 1),
                    (current.x, current.y + 1),
                ]

                for neighbor in neighbors {
                    guard neighbor.0 >= 0, neighbor.0 < image.width, neighbor.1 >= 0, neighbor.1 < image.height else {
                        continue
                    }

                    let maskIndex = neighbor.1 * image.width + neighbor.0
                    guard !visited[maskIndex], isNearBlackBackground(image, x: neighbor.0, y: neighbor.1) else {
                        continue
                    }

                    visited[maskIndex] = true
                    queue.append((neighbor.0, neighbor.1))
                }
            }

            let width = maxX - minX + 1
            let height = maxY - minY + 1
            let imageArea = image.width * image.height
            let componentArea = component.count
            let isLargeHole = componentArea > imageArea / 18 || (width > image.width / 3 && height > image.height / 5)
            guard isLargeHole else {
                continue
            }

            for pixel in component {
                image.pixels[image.index(x: pixel.x, y: pixel.y) + 3] = 0
            }
        }
    }
}

func transparentBounds(of image: ImageBuffer) -> (minX: Int, minY: Int, maxX: Int, maxY: Int)? {
    var minX = image.width
    var minY = image.height
    var maxX = -1
    var maxY = -1

    for y in 0..<image.height {
        for x in 0..<image.width {
            if image.pixels[image.index(x: x, y: y) + 3] > 8 {
                minX = min(minX, x)
                minY = min(minY, y)
                maxX = max(maxX, x)
                maxY = max(maxY, y)
            }
        }
    }

    return maxX >= minX && maxY >= minY ? (minX, minY, maxX, maxY) : nil
}

func crop(_ image: ImageBuffer, padding: Int) -> ImageBuffer {
    guard let bounds = transparentBounds(of: image) else {
        return image
    }

    let minX = max(0, bounds.minX - padding)
    let minY = max(0, bounds.minY - padding)
    let maxX = min(image.width - 1, bounds.maxX + padding)
    let maxY = min(image.height - 1, bounds.maxY + padding)
    let newWidth = maxX - minX + 1
    let newHeight = maxY - minY + 1
    var output = ImageBuffer(width: newWidth, height: newHeight, pixels: [UInt8](repeating: 0, count: newWidth * newHeight * 4))

    for y in 0..<newHeight {
        for x in 0..<newWidth {
            let sourceIndex = image.index(x: minX + x, y: minY + y)
            let outputIndex = output.index(x: x, y: y)
            output.pixels[outputIndex] = image.pixels[sourceIndex]
            output.pixels[outputIndex + 1] = image.pixels[sourceIndex + 1]
            output.pixels[outputIndex + 2] = image.pixels[sourceIndex + 2]
            output.pixels[outputIndex + 3] = image.pixels[sourceIndex + 3]
        }
    }

    return output
}

func writeUnityMeta(path: String, border: (left: Int, bottom: Int, right: Int, top: Int)) {
    let guid = UUID().uuidString.replacingOccurrences(of: "-", with: "").lowercased()
    let meta = """
    fileFormatVersion: 2
    guid: \(guid)
    TextureImporter:
      internalIDToNameTable: []
      externalObjects: {}
      serializedVersion: 12
      mipmaps:
        mipMapMode: 0
        enableMipMap: 0
        sRGBTexture: 1
        linearTexture: 0
        fadeOut: 0
        borderMipMap: 0
        mipMapsPreserveCoverage: 0
        alphaTestReferenceValue: 0.5
        mipMapFadeDistanceStart: 1
        mipMapFadeDistanceEnd: 3
      bumpmap:
        convertToNormalMap: 0
        externalNormalMap: 0
        heightScale: 0.25
        normalMapFilter: 0
      isReadable: 0
      streamingMipmaps: 0
      streamingMipmapsPriority: 0
      vTOnly: 0
      ignoreMasterTextureLimit: 0
      grayScaleToAlpha: 0
      generateCubemap: 6
      cubemapConvolution: 0
      seamlessCubemap: 0
      textureFormat: 1
      maxTextureSize: 2048
      textureSettings:
        serializedVersion: 2
        filterMode: 0
        aniso: 1
        mipBias: 0
        wrapU: 1
        wrapV: 1
        wrapW: 1
      nPOTScale: 0
      lightmap: 0
      compressionQuality: 50
      spriteMode: 1
      spriteExtrude: 1
      spriteMeshType: 1
      alignment: 0
      spritePivot: {x: 0.5, y: 0.5}
      spritePixelsToUnits: 100
      spriteBorder: {x: \(border.left), y: \(border.bottom), z: \(border.right), w: \(border.top)}
      spriteGenerateFallbackPhysicsShape: 1
      alphaUsage: 1
      alphaIsTransparency: 1
      spriteTessellationDetail: -1
      textureType: 8
      textureShape: 1
      singleChannelComponent: 0
      flipbookRows: 1
      flipbookColumns: 1
      maxTextureSizeSet: 0
      compressionQualitySet: 0
      textureFormatSet: 0
      ignorePngGamma: 0
      applyGammaDecoding: 0
      platformSettings: []
      spriteSheet:
        serializedVersion: 2
        sprites: []
        outline: []
        physicsShape: []
        bones: []
        spriteID: 5e97eb03825dee720800000000000000
        internalID: 0
        vertices: []
        indices: 
        edges: []
        weights: []
      secondaryTextures: []
      nameFileIdTable: {}
      userData: 
      assetBundleName: 
      assetBundleVariant: 

    """

    try? meta.write(toFile: path + ".meta", atomically: true, encoding: .utf8)
}

for task in tasks {
    var image = loadImage(path: task.input)
    removeConnectedBackground(from: &image, mode: task.mode)
    if task.removeLargeBlackHoles {
        removeLargeBlackHoles(from: &image)
    }

    let padding = task.border == nil ? 8 : 4
    let cropped = crop(image, padding: padding)
    saveImage(cropped, path: task.output)

    if let border = task.border {
        writeUnityMeta(path: task.output, border: border)
    }

    print("Wrote \(task.output) \(cropped.width)x\(cropped.height)")
}
