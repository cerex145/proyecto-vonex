import os
import re
from secrets import token_urlsafe
from tempfile import TemporaryDirectory
from time import time
from urllib.parse import urlencode, urlsplit

from playwright.sync_api import Error, expect, sync_playwright


BASE_URL = os.environ.get("HNC_TEST_BASE_URL", "https://localhost:7167").rstrip("/")
EMAIL = os.environ["HNC_TEST_EMAIL"]
PASSWORD = os.environ["HNC_TEST_PASSWORD"]
LOGIN = "/Identity/Account/Login"
LOGOUT = "/Identity/Account/Logout"
COOKIE = "__Host-HncContacts"
INVALID_CREDENTIALS = "No se pudo iniciar sesión con esas credenciales."


def password_field(page):
    return page.get_by_label("Contraseña", exact=True)


def fill_password(page, value):
    try:
        password_field(page).fill(value)
    except Error:
        raise AssertionError("No se pudo rellenar el campo de contraseña.") from None


def sign_in(page, password=PASSWORD):
    page.get_by_label("Correo", exact=True).fill(EMAIL)
    fill_password(page, password)
    page.get_by_role("button", name="Entrar", exact=True).click()


def auth_cookie(context):
    return next((cookie for cookie in context.cookies() if cookie["name"] == COOKIE), None)


def luminance(color):
    channels = [int(channel) / 255 for channel in re.findall(r"\d+", color)[:3]]
    linear = [value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4 for value in channels]
    return sum(value * weight for value, weight in zip(linear, (0.2126, 0.7152, 0.0722), strict=True))


def check_contrast(locator, label, property_name="color", minimum=4.5, outside=False):
    foreground, background = locator.evaluate(
        """(element, [propertyName, outside]) => {
            const foreground = getComputedStyle(element)[propertyName];
            let layer = outside ? element.parentElement : element;
            while (layer) {
                const background = getComputedStyle(layer).backgroundColor;
                if (background !== "rgba(0, 0, 0, 0)") return [foreground, background];
                layer = layer.parentElement;
            }
            return [foreground, "rgb(255, 255, 255)"];
        }""",
        [property_name, outside],
    )
    dark, light = sorted((luminance(foreground), luminance(background)))
    ratio = (light + 0.05) / (dark + 0.05)
    assert ratio >= minimum, f"{label}: contraste {ratio:.2f}:1, esperado al menos {minimum}:1"
    return ratio


def check_visible_focus(button, label):
    expect(button).to_be_focused()
    assert button.evaluate(
        """element => {
            const style = getComputedStyle(element);
            return element.matches(":focus-visible") && style.outlineStyle !== "none"
                && parseFloat(style.outlineWidth) > 0;
        }"""
    ), f"{label}: falta un indicador visible de foco"
    return check_contrast(button, label, "outlineColor", minimum=3, outside=True)


def check_keyboard(page):
    email = page.get_by_label("Correo", exact=True)
    password = password_field(page)
    toggle = page.get_by_role("button", name="Mostrar contraseña", exact=True)
    expect(toggle).to_have_attribute("aria-controls", "Input_Password")
    assert toggle.get_attribute("aria-pressed") is None
    expect(password).to_have_attribute("type", "password")

    email.focus()
    page.keyboard.press("Tab")
    expect(password).to_be_focused()
    page.keyboard.press("Tab")
    toggle_focus = check_visible_focus(toggle, "Foco de Mostrar contraseña")
    page.keyboard.press("Space")
    hidden_toggle = page.get_by_role("button", name="Ocultar contraseña", exact=True)
    expect(hidden_toggle).to_be_focused()
    expect(password).to_have_attribute("type", "text")
    page.keyboard.press("Enter")
    expect(toggle).to_be_focused()
    expect(password).to_have_attribute("type", "password")
    page.keyboard.press("Tab")
    submit_focus = check_visible_focus(page.get_by_role("button", name="Entrar", exact=True), "Foco de Entrar")
    print(f"Foco a {page.viewport_size['width']} px: Mostrar {toggle_focus:.2f}:1, Entrar {submit_focus:.2f}:1.")


def check_page_contrast(page):
    for selector, label in (
        ("#login-title", "Título"),
        (".login-heading p", "Texto secundario"),
        (".login-session-note", "Nota de sesión"),
        (".login-password-toggle", "Mostrar contraseña"),
        (".login-submit", "Entrar"),
        (".login-example-label", "Etiqueta de ficha"),
    ):
        ratio = check_contrast(page.locator(selector), label)
        print(f"{label}: {ratio:.2f}:1.")

    ratio = check_contrast(page.get_by_label("Correo", exact=True), "Borde de Correo", "borderTopColor", minimum=3)
    print(f"Borde de Correo: {ratio:.2f}:1.")


def check_layout(page, *, mobile):
    form = page.locator(".login-panel").bounding_box()
    example = page.locator(".login-example").bounding_box()
    email = page.get_by_label("Correo", exact=True).bounding_box()
    password = password_field(page).bounding_box()
    assert form and example and email and password
    assert page.evaluate("document.documentElement.scrollWidth <= innerWidth")
    assert email["height"] >= 40 and abs(email["height"] - password["height"]) <= 1

    if mobile:
        assert form["y"] + form["height"] <= example["y"]
    else:
        assert form["x"] + form["width"] <= example["x"]
        assert abs(form["y"] - example["y"]) <= 1


def check_field_errors(page):
    email = page.get_by_label("Correo", exact=True)
    email.locator("xpath=ancestor::form").evaluate("(form) => { form.noValidate = true; }")
    email.fill("correo-incompleto")
    page.get_by_role("button", name="Entrar", exact=True).click()
    for field, error_id, message in (
        (email, "Input_Email-error", "Introduce un correo válido."),
        (password_field(page), "Input_Password-error", "Introduce la contraseña."),
    ):
        expect(page.locator(f"#{error_id}")).to_have_text(message)
        assert error_id in (field.get_attribute("aria-describedby") or "").split()
        ratio = check_contrast(page.locator(f"#{error_id}"), "Error de campo")
        print(f"{error_id}: {ratio:.2f}:1.")


def expect_path(page, path):
    page.wait_for_url(lambda url: urlsplit(url).path == path, wait_until="networkidle")
    assert page.url.startswith(BASE_URL + "/")


def check_page_width(page):
    path = urlsplit(page.url).path
    width = page.viewport_size["width"]
    assert page.evaluate("document.documentElement.scrollWidth <= innerWidth"), f"{path}: desbordamiento a {width} px."


def open_mobile_navigation(page):
    page.wait_for_load_state("networkidle")
    check_page_width(page)
    toggle = page.get_by_role("button", name="Abrir navegación", exact=True)
    menu_id = toggle.get_attribute("aria-controls")
    assert menu_id
    menu = page.locator(f"[id='{menu_id}']")
    expect(menu).to_have_count(1)
    expect(toggle).to_have_attribute("aria-expanded", "false")
    for _ in range(3):  # Skip link, brand, then menu toggle.
        page.keyboard.press("Tab")
    check_visible_focus(toggle, "Foco de Abrir navegación")
    page.keyboard.press("Enter")
    expect(toggle).to_have_attribute("aria-expanded", "true")
    expect(menu).to_have_class(re.compile(r"\bshow\b"))
    check_page_width(page)
    return menu


def check_mobile_navigation(page):
    menu = open_mobile_navigation(page)
    directory = menu.get_by_role("link", name="Directorio", exact=True)
    expect(directory).to_have_attribute("aria-current", "page")
    page.keyboard.press("Tab")
    directory_focus = check_visible_focus(directory, "Foco de Directorio")
    directory_contrast = check_contrast(directory, "Enlace Directorio")
    page.keyboard.press("Tab")
    audit = menu.get_by_role("link", name="Bitácora", exact=True)
    audit_focus = check_visible_focus(audit, "Foco de Bitácora")
    audit_contrast = check_contrast(audit, "Enlace Bitácora")
    print(f"Navegación a 360 px: foco Directorio {directory_focus:.2f}:1, Bitácora {audit_focus:.2f}:1; "
          f"texto {directory_contrast:.2f}:1 y {audit_contrast:.2f}:1.")
    page.keyboard.press("Enter")
    expect_path(page, "/Audit")

    menu = open_mobile_navigation(page)
    expect(menu.get_by_role("link", name="Bitácora", exact=True)).to_have_attribute("aria-current", "page")
    expect(menu.get_by_role("link", name="Directorio", exact=True)).not_to_have_attribute("aria-current", "page")
    privacy = menu.get_by_role("link", name="Privacidad", exact=True)
    for _ in range(3):
        page.keyboard.press("Tab")
    expect(privacy).to_be_focused()
    page.keyboard.press("Enter")
    expect_path(page, "/Privacy")

    menu = open_mobile_navigation(page)
    expect(menu.get_by_role("link", name="Privacidad", exact=True)).to_have_attribute("aria-current", "page")
    account = menu.get_by_role("link", name=re.compile(r"^Cuenta\b"))
    for _ in range(4):
        page.keyboard.press("Tab")
    expect(account).to_be_focused()
    page.keyboard.press("Enter")
    page.wait_for_url(lambda url: urlsplit(url).path.startswith("/Identity/Account/Manage"))

    menu = open_mobile_navigation(page)
    expect(menu.get_by_role("link", name=re.compile(r"^Cuenta\b"))).to_have_attribute("aria-current", "page")
    logout = menu.get_by_role("button", name="Cerrar sesión", exact=True)
    for _ in range(5):
        page.keyboard.press("Tab")
    expect(logout).to_be_focused()
    page.keyboard.press("Enter")
    expect_path(page, LOGIN)
    page.goto(BASE_URL + "/Audit")
    expect_path(page, LOGIN)
    sign_in(page)
    expect_path(page, "/Audit")


def check_mobile_accessibility(page):
    page.emulate_media(reduced_motion="reduce")
    page.goto(BASE_URL + "/Contacts", wait_until="networkidle")
    assert page.evaluate('matchMedia("(prefers-reduced-motion: reduce)").matches')

    skip_link = page.get_by_role("link", name="Saltar al contenido", exact=True)
    page.keyboard.press("Tab")
    check_visible_focus(skip_link, "Foco de Saltar al contenido")
    page.keyboard.press("Enter")
    main = page.get_by_role("main")
    expect(main).to_be_focused()
    page.keyboard.press("Tab")
    create_link = main.locator("header").get_by_role("link", name="Agregar contacto", exact=True)
    expect(create_link).to_be_focused()

    toggle = page.get_by_role("button", name="Abrir navegación", exact=True)
    longest_animation = toggle.evaluate("""button => {
        const menu = document.getElementById(button.getAttribute("aria-controls"));
        button.click();
        const durations = menu.getAnimations({ subtree: true })
            .map(animation => animation.effect.getComputedTiming().endTime);
        return Math.max(0, ...durations);
    }""")
    expect(toggle).to_have_attribute("aria-expanded", "true")
    expect(page.get_by_role("link", name="Directorio", exact=True)).to_be_visible()
    assert longest_animation <= 1, f"El menú animó durante {longest_animation} ms con movimiento reducido."
    check_page_width(page)
    print(f"Salto al contenido y movimiento reducido a 360 px verificados ({longest_animation:g} ms).")


def check_mobile(chromium):
    with chromium.launch(headless=True) as browser:
        page = browser.new_page(ignore_https_errors=True, viewport={"width": 360, "height": 780})
        page_errors = []
        page.on("pageerror", lambda error: page_errors.append(str(error)))
        page.goto(BASE_URL + LOGIN, wait_until="networkidle")
        expect(page.get_by_role("heading", name="Iniciar sesión", exact=True)).to_be_visible()
        check_layout(page, mobile=True)
        check_keyboard(page)
        page.get_by_label("Correo", exact=True).fill(EMAIL)
        fill_password(page, PASSWORD)
        page.keyboard.press("Enter")
        expect_path(page, "/Contacts")
        check_mobile_navigation(page)
        check_mobile_accessibility(page)
        assert not page_errors, f"Errores de JavaScript en acceso y navegación móvil: {page_errors}"


def check_desktop(chromium):
    options = {"headless": True, "ignore_https_errors": True, "viewport": {"width": 1365, "height": 900}}
    with TemporaryDirectory(prefix="hnc-login-profile-") as profile:
        with chromium.launch_persistent_context(profile, **options) as context:
            page = context.pages[0]
            page.goto(BASE_URL + "/Contacts?category=Both", wait_until="networkidle")
            expect_path(page, LOGIN)
            check_layout(page, mobile=False)
            check_page_contrast(page)
            check_keyboard(page)
            check_field_errors(page)
            assert auth_cookie(context) is None
            expect(page.get_by_role("button", name="Mostrar contraseña", exact=True)).to_be_visible()

            response = context.request.post(BASE_URL + LOGIN)
            assert response.status == 400
            sign_in(page, password="Q9!" + token_urlsafe(24))
            error = page.get_by_text(INVALID_CREDENTIALS, exact=True)
            expect(error).to_be_visible()
            ratio = check_contrast(error, "Error de credenciales")
            print(f"Error genérico de credenciales: {ratio:.2f}:1.")
            assert auth_cookie(context) is None

            sign_in(page)
            expect_path(page, "/Contacts")
            assert urlsplit(page.url).query == "category=Both"
            cookie = auth_cookie(context)
            assert cookie and cookie["expires"] > 0 and cookie["secure"] and cookie["httpOnly"]
            expires = cookie["expires"]
            assert abs(expires - time() - 7 * 24 * 60 * 60) < 120

        with chromium.launch_persistent_context(profile, **options) as context:
            page = context.pages[0]
            response = page.goto(BASE_URL + "/Contacts")
            assert response and response.status == 200
            expect_path(page, "/Contacts")
            retained_cookie = auth_cookie(context)
            assert retained_cookie and retained_cookie["expires"] == expires

            page.goto(BASE_URL + "/Contacts/Create")
            expect_path(page, "/Contacts/Create")
            expect(page.get_by_role("link", name="Directorio", exact=True)).to_have_attribute("aria-current", "location")
            for width in (576, 640, 768):
                page.set_viewport_size({"width": width, "height": 900})
                check_page_width(page)
            page.set_viewport_size(options["viewport"])

            assert context.request.post(BASE_URL + LOGOUT).status == 400
            assert auth_cookie(context) is not None
            page.get_by_role("button", name="Cerrar sesión", exact=True).click()
            expect_path(page, LOGIN)
            assert auth_cookie(context) is None
            page.goto(BASE_URL + "/Contacts")
            expect_path(page, LOGIN)

            page.route("https://example.invalid/**", lambda route: route.abort())
            for target in ("https://example.invalid/otra-pagina", "//example.invalid/otra-pagina"):
                query = urlencode({"ReturnUrl": target})
                page.goto(f"{BASE_URL}{LOGIN}?{query}")
                sign_in(page)
                expect_path(page, "/Contacts")
                page.get_by_role("button", name="Cerrar sesión", exact=True).click()
                expect_path(page, LOGIN)


if __name__ == "__main__":
    with sync_playwright() as playwright:
        check_mobile(playwright.chromium)
        check_desktop(playwright.chromium)
    print("Acceso y navegación verificados: escritorio y 360 px, teclado, errores, retorno, persistencia y cierre.")
