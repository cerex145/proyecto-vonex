(() => {
    const toggle = document.querySelector("[data-password-toggle]");
    const password = document.getElementById("Input_Password");

    if (!(toggle instanceof HTMLButtonElement) || !(password instanceof HTMLInputElement)) {
        return;
    }

    toggle.addEventListener("click", () => {
        const isVisible = password.type === "password";
        password.type = isVisible ? "text" : "password";
        toggle.textContent = isVisible ? "Ocultar contraseña" : "Mostrar contraseña";
    });

    toggle.hidden = false;
})();
