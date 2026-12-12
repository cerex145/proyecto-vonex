(() => {
    document.querySelectorAll("[data-photo-editor]").forEach((editor) => {
        const input = editor.querySelector("[data-photo-input]");
        const preview = editor.querySelector("[data-photo-preview-image]");
        const placeholder = editor.querySelector("[data-photo-placeholder]");
        const originalSource = preview.getAttribute("src");
        const originalAlt = preview.alt;
        const originalPreviewHidden = preview.hidden;
        const originalPlaceholderHidden = placeholder.hidden;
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
        });

        window.addEventListener("pagehide", () => {
            if (objectUrl) {
                URL.revokeObjectURL(objectUrl);
            }
        }, { once: true });
    });
})();
