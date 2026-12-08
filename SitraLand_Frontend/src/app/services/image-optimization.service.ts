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

  /**
   * Builds smaller WebP derivatives in the browser so the production server
   * does not need native image codecs or OS-specific dependencies.
   */
  async createResponsiveVariants(
    file: File,
    widths: number[] = [160, 240, 320, 480, 640, 960, 1280, 1600]
  ): Promise<Array<{ width: number; imageBase64: string }>> {
    if (!file.type.startsWith('image/') || typeof createImageBitmap !== 'function') return [];
    let bitmap: ImageBitmap | null = null;
    try {
      bitmap = await createImageBitmap(file);
      const results: Array<{ width: number; imageBase64: string }> = [];
      let totalEncodedBytes = 0;
      for (const width of [...new Set(widths)].sort((a, b) => a - b)) {
        if (!Number.isInteger(width) || width < 160 || width > 1920 || width >= bitmap.width) continue;
        const height = Math.max(1, Math.round(bitmap.height * (width / bitmap.width)));
        const canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        const context = canvas.getContext('2d');
        if (!context) continue;
        context.drawImage(bitmap, 0, 0, width, height);
        const blob = await new Promise<Blob | null>(resolve =>
          canvas.toBlob(resolve, 'image/webp', 0.82)
        );
        if (!blob || blob.type !== 'image/webp' || blob.size >= file.size || blob.size > 5 * 1024 * 1024) continue;
        if (totalEncodedBytes + blob.size > 18 * 1024 * 1024) break;
        totalEncodedBytes += blob.size;
        const dataUrl = await this.readBlobAsDataUrl(blob);
        const comma = dataUrl.indexOf(',');
        if (comma >= 0) results.push({ width, imageBase64: dataUrl.slice(comma + 1) });
      }
      return results;
    } catch {
      return [];
    } finally {
      bitmap?.close();
    }
  }

  private readBlobAsDataUrl(blob: Blob): Promise<string> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => typeof reader.result === 'string'
        ? resolve(reader.result)
        : reject(new Error('Unable to read image data'));
      reader.onerror = () => reject(reader.error || new Error('Unable to read image data'));
      reader.readAsDataURL(blob);
    });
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
