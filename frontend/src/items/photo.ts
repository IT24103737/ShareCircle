const acceptedTypes = new Set(['image/jpeg', 'image/png', 'image/webp'])

export async function prepareListingPhoto(file: File): Promise<Blob> {
  if (!acceptedTypes.has(file.type) || file.size > 12 * 1024 * 1024) {
    throw new Error('Choose a JPG, PNG, or WebP photo smaller than 12 MB.')
  }

  const image = await createImageBitmap(file)
  try {
    const maxSide = 2048
    const scale = Math.min(1, maxSide / Math.max(image.width, image.height))
    const canvas = document.createElement('canvas')
    canvas.width = Math.max(1, Math.round(image.width * scale))
    canvas.height = Math.max(1, Math.round(image.height * scale))
    const context = canvas.getContext('2d')
    if (!context) throw new Error('This browser cannot prepare the photo.')
    context.drawImage(image, 0, 0, canvas.width, canvas.height)

    const png = await new Promise<Blob>((resolve, reject) => {
      canvas.toBlob((blob) => blob ? resolve(blob) : reject(new Error('Could not prepare the photo.')), 'image/png')
    })
    if (png.size > 5 * 1024 * 1024) {
      throw new Error('The prepared photo is too large. Please choose a smaller image.')
    }
    return png
  } finally {
    image.close()
  }
}
