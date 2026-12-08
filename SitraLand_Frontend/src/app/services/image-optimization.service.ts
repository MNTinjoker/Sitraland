import { Injectable } from '@angular/core';

export interface ImageOptimizationResult {
  file: File;
  dataUrl: string;
  optimized: boolean;
}

@Injectable({ providedIn: 'root' })
export class ImageOptimizationService {
  /**
   * Compress newly selected raster images in the browser.
   * If WebP encoding is unavailable or does not reduce the payload, the original
   * file is returned unchanged. ICO and unsupported files are never converted.
   */
  async optimize(
    file: File,
    options: { maxDimension?: number; quality?: number } = {}
  ): Promise<ImageOptimizationResult> {
    const original = async (): Promise<ImageOptimizationResult> => ({
      file,
      dataUrl: await this.readAsDataUrl(file),
      optimized: false
    });
    const extension = file.name.split('.').pop()?.toLowerCase() || '';
    if (!['jpg', 'jpeg', 'png', 'webp'].includes(extension) || !file.type.startsWith('image/')) {
      return await original();
    }

    let bitmap: ImageBitmap | null = null;
    try {
      if (typeof createImageBitmap !== 'function') {
        return await original();
      }

      bitmap = await createImageBitmap(file);
      const maxDimension = Math.max(320, options.maxDimension ?? 1600);
      const scale = Math.min(1, maxDimension / Math.max(bitmap.width, bitmap.height));
      const width = Math.max(1, Math.round(bitmap.width * scale));
      const height = Math.max(1, Math.round(bitmap.height * scale));
      const canvas = document.createElement('canvas');
      canvas.width = width;
      canvas.height = height;
      const context = canvas.getContext('2d');
      if (!context) return await original();

      // Canvas retains alpha transparency for PNG/WebP source images.
      context.drawImage(bitmap, 0, 0, width, height);
      const blob = await new Promise<Blob | null>(resolve =>
        canvas.toBlob(resolve, 'image/webp', options.quality ?? 0.88)
      );

      if (!blob || blob.type !== 'image/webp' || blob.size >= file.size) {
        return await original();
      }

      const optimizedFile = new File(
        [blob],
        file.name.replace(/\.[^.]+$/, '') + '.webp',
        { type: 'image/webp', lastModified: file.lastModified }
      );
      return {
        file: optimizedFile,
        dataUrl: await this.readAsDataUrl(optimizedFile),
        optimized: true
      };
    } catch {
      // A conversion failure must never prevent a valid original upload.
      return await original();
    } finally {
      bitmap?.close();
    }
  }

  private readAsDataUrl(file: File): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => typeof reader.result === 'string'
        ? resolve(reader.result)
        : reject(new Error('Unable to read image data'));
      reader.onerror = () => reject(reader.error || new Error('Unable to read image data'));
      reader.readAsDataURL(file);
    });
  }
}
