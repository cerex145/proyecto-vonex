(() => {
    const updateRows = (collection) => {
        const prefix = collection.dataset.prefix;
        const labelText = collection.dataset.label;
        const inputType = collection.dataset.kind;
        const list = collection.querySelector("[data-contact-items]");

        list.querySelectorAll("[data-contact-row]").forEach((row, index) => {
            const input = row.querySelector("input");
            const label = row.querySelector("label");
            const error = row.querySelector("[data-valmsg-for]");
            const remove = row.querySelector("[data-remove-contact-item]");
            const id = `${prefix.replace(/\./g, "_")}_${index}`;

            input.name = `${prefix}[${index}]`;
            input.id = id;
            input.type = inputType;
            input.setAttribute("aria-describedby", `${id}-error`);
            label.htmlFor = id;
            label.textContent = `${labelText} ${index + 1}`;
            error.id = `${id}-error`;
            error.dataset.valmsgFor = input.name;
            remove.setAttribute("aria-label", `Quitar ${labelText.toLowerCase()} ${index + 1}`);
        });
    };

    document.querySelectorAll("[data-contact-collection]").forEach(updateRows);

    document.addEventListener("click", (event) => {
        const addButton = event.target.closest("[data-add-contact-item]");
        if (addButton) {
            const collection = addButton.closest("[data-contact-collection]");
            const list = collection.querySelector("[data-contact-items]");
            const labelText = collection.dataset.label;
            const status = collection.querySelector("[data-contact-status]");
            const row = document.createElement("div");
            const field = document.createElement("div");
            const label = document.createElement("label");
            const input = document.createElement("input");
            const error = document.createElement("span");
            const remove = document.createElement("button");

            row.className = "contact-input-row";
            row.dataset.contactRow = "";
            field.className = "form-field";
            input.className = "form-control";
            input.autocomplete = collection.dataset.kind === "tel" ? "tel" : "email";
            input.inputMode = collection.dataset.kind === "tel" ? "tel" : "email";
            label.htmlFor = "";
            error.className = "field-validation-error";
            error.setAttribute("aria-live", "polite");
            error.dataset.valmsgFor = "";
            remove.type = "button";
            remove.className = "button-remove";
            remove.dataset.removeContactItem = "";
            remove.textContent = "Quitar";

            field.append(label, input, error);
            row.append(field, remove);
            list.append(row);
            updateRows(collection);
            status.textContent = `${labelText} ${list.querySelectorAll("[data-contact-row]").length} agregado.`;
            list.lastElementChild.querySelector("input").focus();
            return;
        }

        const removeButton = event.target.closest("[data-remove-contact-item]");
        if (removeButton) {
            const collection = removeButton.closest("[data-contact-collection]");
            const row = removeButton.closest("[data-contact-row]");
            const rows = [...collection.querySelectorAll("[data-contact-row]")];
            const currentIndex = rows.indexOf(row);
            const nextRow = rows[currentIndex + 1] || rows[currentIndex - 1];
            const add = collection.querySelector("[data-add-contact-item]");
            const status = collection.querySelector("[data-contact-status]");
            const removedLabel = row.querySelector("label").textContent;

            row.remove();
            updateRows(collection);
            status.textContent = `${removedLabel} quitado.`;
            (nextRow?.querySelector("input") || add).focus();
        }
    });
})();
