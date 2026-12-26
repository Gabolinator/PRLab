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

        window.prlabExport.download(fileName, content, contentType);
        return true;
    }
};

(() => {
    const directories = new Map();

    window.prlabExport.chooseDirectory = async function (key) {
        if (typeof window.showDirectoryPicker !== "function") return "";
        try {
            const directory = await window.showDirectoryPicker({ mode: "readwrite" });
            directories.set(key, directory);
            return directory.name;
        } catch (error) {
            if (error.name === "AbortError") return null;
            if (error.name === "SecurityError" || error.name === "NotAllowedError") return "";
            throw error;
        }
    };

    window.prlabExport.saveToDirectory = async function (key, name, content, contentType) {
        const directory = directories.get(key);
        if (!directory) throw new Error("Choose a destination directory again.");
        let handle;
        try {
            handle = await directory.getFileHandle(name);
        } catch (error) {
            if (error.name !== "NotFoundError") throw error;
        }
        if (handle && !window.confirm("Overwrite " + name + "?")) return false;
        handle ??= await directory.getFileHandle(name, { create: true });
        const writer = await handle.createWritable();
        try {
            await writer.write(new Blob([content], { type: contentType }));
            await writer.close();
        } catch (error) {
            await writer.abort();
            throw error;
        }
        return true;
    };

    window.prlabExport.download = function (name, content, contentType) {
        const url = URL.createObjectURL(new Blob([content], { type: contentType }));
        const anchor = document.createElement("a");
        anchor.href = url;
        anchor.download = name;
        document.body.appendChild(anchor);
        anchor.click();
        anchor.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    };

    window.prlabExport.releaseDirectory = key => directories.delete(key);
})();
