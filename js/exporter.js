/**
 * Exporter utilities:
 * Formats scripts to the standard delimiter format,
 * handles clipboard copying, and handles browser file downloads.
 */

const Exporter = {
  /**
   * Formats an array of scripts into the required standard delimiter format:
   * ------------------------
   * 1. <name> - Start
   * ------------------------
   *
   * script....
   *
   * ------------------------
   * <name> - End
   * ------------------------
   */
  formatCombinedScripts(scripts) {
    if (!scripts || scripts.length === 0) return '';

    return scripts
      .map((script, index) => {
        const orderNum = index + 1;
        const name = script.name || 'Untitled Script';
        const content = (script.content || '').trim();

        const divider = '------------------------';
        return `${divider}\n${orderNum}. ${name} - Start\n${divider}\n\n${content}\n\n${divider}\n${name} - End\n${divider}`;
      })
      .join('\n\n\n');
  },

  /**
   * Copies text to the system clipboard with modern API and legacy fallback.
   */
  async copyToClipboard(text) {
    if (!text) {
      throw new Error('Nothing to copy.');
    }

    if (navigator.clipboard && window.isSecureContext) {
      await navigator.clipboard.writeText(text);
      return true;
    }

    // Fallback for non-https or older environments
    const textarea = document.createElement('textarea');
    textarea.value = text;
    textarea.style.position = 'fixed';
    textarea.style.left = '-999999px';
    textarea.style.top = '-999999px';
    document.body.appendChild(textarea);
    textarea.focus();
    textarea.select();

    try {
      const successful = document.execCommand('copy');
      document.body.removeChild(textarea);
      if (!successful) throw new Error('execCommand copy failed');
      return true;
    } catch (err) {
      document.body.removeChild(textarea);
      throw err;
    }
  },

  /**
   * Triggers a browser file download of given content with a specified filename.
   */
  downloadFile(filename, content, mimeType = 'text/sql;charset=utf-8;') {
    if (!filename.toLowerCase().endsWith('.sql')) {
      filename += '.sql';
    }

    const blob = new Blob([content], { type: mimeType });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    setTimeout(() => {
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    }, 150);
  },

  /**
   * Generates default suggested file name:
   * <project-name> <release-name> <db-name> <env>.sql
   */
  generateDefaultFilename(projectName, releaseName, dbName, envName) {
    const parts = [projectName, releaseName, dbName, envName]
      .filter((part) => part && part.trim().length > 0)
      .map((part) => part.trim().replace(/[/\\?%*:|"<>]/g, '_'));

    let name = parts.join(' ');
    if (!name) name = 'scripts';
    return `${name}.sql`;
  }
};

window.Exporter = Exporter;
