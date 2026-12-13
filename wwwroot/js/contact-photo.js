(() => {
    document.querySelectorAll("[data-photo-editor]").forEach((editor) => {
        const input = editor.querySelector("[data-photo-input]");
        const preview = editor.querySelector("[data-photo-preview-image]");
        const placeholder = editor.querySelector("[data-photo-placeholder]");
        const status = editor.querySelector("[data-photo-status]");
        const originalSource = preview.getAttribute("src");
        const originalAlt = preview.alt;
        const originalPreviewHidden = preview.hidden;
        const originalPlaceholderHidden = placeholder.hidden;
        const originalStatus = status.textContent;
        let objectUrl;

        input.addEventListener("change", () => {
            const file = input.files?.[0];
            if (!file) {
                if (objectUrl) {
                    URL.revokeObjectURL(objectUrl);
                    objectUrl = undefined;
                }
                if (originalSource) {
                    preview.src = originalSource;
                }
                preview.alt = originalAlt;
                preview.hidden = originalPreviewHidden;
                placeholder.hidden = originalPlaceholderHidden;
                status.textContent = originalStatus;
                return;
            }

            if (objectUrl) {
                URL.revokeObjectURL(objectUrl);
            }
            objectUrl = URL.createObjectURL(file);
            preview.src = objectUrl;
            preview.alt = "Vista previa de la foto seleccionada";
            preview.hidden = false;
            placeholder.hidden = true;
            status.textContent = "Archivo seleccionado. El servidor comprobará el formato y el tamaño al guardar.";
        });

        window.addEventListener("pagehide", () => {
            if (objectUrl) {
                URL.revokeObjectURL(objectUrl);
            }
        }, { once: true });
    });
})();
