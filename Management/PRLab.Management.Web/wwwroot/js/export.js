window.prlabExport = {
    async save(fileName, content, contentType, extension, formatName) {
        const blob = new Blob([content], { type: contentType });
        if (typeof window.showSaveFilePicker === "function") {
            let handle;
            try {
                handle = await window.showSaveFilePicker({
                    suggestedName: fileName,
                    types: [{ description: formatName, accept: { [contentType]: [extension] } }]
                });
            } catch (error) {
                if (error.name === "AbortError") return false;
                if (error.name !== "SecurityError" && error.name !== "NotAllowedError") throw error;
            }
            if (handle) {
                const writer = await handle.createWritable();
                await writer.write(blob);
                await writer.close();
                return true;
            }
        }

        const url = URL.createObjectURL(blob);
        const anchor = document.createElement("a");
        anchor.href = url;
        anchor.download = fileName;
        document.body.appendChild(anchor);
        anchor.click();
        anchor.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
        return true;
    }
};
