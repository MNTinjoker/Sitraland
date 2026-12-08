import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';

/** URLs for cached, server-generated WebP variants of public product/site images. */
@Injectable({ providedIn: 'root' })
export class ResponsiveImageService {
  private readonly imageBase = environment.url.replace(/\/$/, '') + '/images/';

  url(path: string | null | undefined, width: number): string {
    const normalized = this.normalizePath(path);
    if (!normalized) return path || '';
    const [folder, fileName] = normalized.split('/');
    return this.variantUrl(folder, fileName, width);
  }

  srcSet(path: string | null | undefined, widths: number[]): string {
    const normalized = this.normalizePath(path);
    if (!normalized) return '';
    const [folder, fileName] = normalized.split('/');
    return this.buildSrcSet(folder, fileName, widths);
  }

  urlFromUrl(url: string | null | undefined, width: number): string {
    const normalized = this.pathFromUrl(url);
    return normalized ? this.url(normalized, width) : (url || '');
  }

  srcSetFromUrl(url: string | null | undefined, widths: number[]): string {
    const normalized = this.pathFromUrl(url);
    return normalized ? this.srcSet(normalized, widths) : '';
  }

  private pathFromUrl(url?: string | null): string | null {
    if (!url || !url.startsWith(this.imageBase)) return null;
    const relative = url.slice(this.imageBase.length).split(/[?#]/, 1)[0];
    try { return this.normalizePath(decodeURIComponent(relative)); }
    catch { return null; }
  }

  private normalizePath(path?: string | null): string | null {
    if (!path) return null;
    const value = path.replace(/\\/g, '/').replace(/^\/+/, '');
    const parts = value.split('/');
    if (parts.length !== 2 || !['Products', 'Site'].includes(parts[0]) ||
        !/^[a-zA-Z0-9._-]+\.(jpg|jpeg|png|webp)$/i.test(parts[1]) ||
        parts[1] === '.' || parts[1] === '..') return null;
    return value;
  }

  private buildSrcSet(folder: string, fileName: string, widths: number[]): string {
    const supportedWidths = new Set([160, 240, 320, 480, 640, 800, 960, 1280, 1600, 1920]);
    return [...new Set(widths)]
      .filter(width => Number.isInteger(width) && supportedWidths.has(width))
      .sort((a, b) => a - b)
      .map(width => `${this.variantUrl(folder, fileName, width)} ${width}w`)
      .join(', ');
  }

  private variantUrl(folder: string, fileName: string, width: number): string {
    const safeWidth = Number.isInteger(width) && width >= 160 && width <= 1920 ? width : 640;
    return `${environment.url.replace(/\/$/, '')}/api/imageVariants/${folder}/${encodeURIComponent(fileName)}?width=${safeWidth}`;
  }
}
