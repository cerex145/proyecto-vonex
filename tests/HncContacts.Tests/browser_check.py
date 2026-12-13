import os
import struct
from secrets import randbelow
import zlib

from playwright.sync_api import sync_playwright


base_url = os.environ.get("HNC_TEST_BASE_URL", "https://localhost:7167")
test_email = os.environ["HNC_TEST_EMAIL"]
test_password = os.environ["HNC_TEST_PASSWORD"]
png_signature = b"\x89PNG\r\n\x1a\n"


def png_fixture(red, green, blue):
    def chunk(name, data):
        body = name + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body))

    header = struct.pack(">IIBBBBB", 1, 1, 8, 6, 0, 0, 0)
    pixel = b"\x00" + bytes((red, green, blue, 255))
    return png_signature + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(pixel)) + chunk(b"IEND", b"")


phone_one = "900000001"
phone_two = "+51900000002"
phone_three = "900000003"
phone_edit = "+51900000004"
email_one = "uno@example.test"
email_two = "dos@example.test"
email_three = "tres@example.test"
email_edit = "nuevo@example.test"
test_dni = str(10_000_000 + randbelow(90_000_000))
test_dni_two = str(10_000_000 + randbelow(90_000_000))
photo_one = png_fixture(20, 100, 160)
photo_two = png_fixture(180, 70, 40)
page_errors = []

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(headless=True)
    context = browser.new_context(ignore_https_errors=True, viewport={"width": 1365, "height": 900})
    page = context.new_page()
    page.on("pageerror", lambda error: page_errors.append(str(error)))

    anonymous_response = page.goto(f"{base_url}/Contacts")
    page.wait_for_load_state("networkidle")
    assert anonymous_response is not None and anonymous_response.status == 200
    assert "/Identity/Account/Login" in page.url, page.url
    page.goto(f"{base_url}/Contacts/Photo/1")
    page.wait_for_load_state("networkidle")
    assert "/Identity/Account/Login" in page.url, page.url
    page.goto(f"{base_url}/Audit")
    page.wait_for_load_state("networkidle")
    assert "/Identity/Account/Login" in page.url, page.url

    page.get_by_label("Correo").fill(test_email)
    page.get_by_label("Contraseña").fill(test_password)
    page.get_by_role("button", name="Entrar").click()
    page.wait_for_load_state("networkidle")
    assert "/Identity/Account/Login" not in page.url, page.url

    routes = {
        "/Contacts": 200,
        "/Contacts/Create": 200,
        "/Contacts/Details/999999": 404,
        "/Contacts/Edit/999999": 404,
        "/Contacts/Delete/999999": 404,
        "/Contacts/Photo/999999": 404,
        "/Audit": 200,
    }
    for path, expected_status in routes.items():
        response = page.goto(f"{base_url}{path}")
        assert response is not None and response.status == expected_status, (path, response.status if response else None)
        page.wait_for_load_state("networkidle")
    assert page.get_by_role("link", name="Bitácora").is_visible()

    page.goto(f"{base_url}/Audit")
    page.wait_for_load_state("networkidle")
    assert page.get_by_role("heading", name="Bitácora de cambios").is_visible()
    assert page.get_by_role("heading", name="Todavía no hay cambios registrados").is_visible()

    page.goto(f"{base_url}/Contacts/Create")
    page.wait_for_load_state("networkidle")
    page.set_viewport_size({"width": 360, "height": 800})
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")
    assert page.locator("#phone-items input").count() == 1
    assert page.locator("#email-items input").count() == 1

    page.get_by_label("Nombres").fill("Prueba")
    page.get_by_label("Apellidos").fill("Directorio")
    page.get_by_label("DNI").fill("1")
    page.get_by_label("Tipo de contacto").select_option("Both")
    page.locator("#phone-items input").nth(0).fill(phone_one)
    page.locator("#email-items input").nth(0).fill(email_one)

    page.get_by_role("button", name="Agregar teléfono").click()
    phone_status = page.locator('section[aria-labelledby="phones-title"] [data-contact-status]')
    assert phone_status.inner_text() == "Teléfono 2 agregado."
    assert page.evaluate("document.activeElement?.id === 'Input_Phones_1'")
    page.locator("#phone-items input").nth(1).fill(phone_two)
    page.get_by_role("button", name="Agregar teléfono").click()
    assert phone_status.inner_text() == "Teléfono 3 agregado."
    page.locator("#phone-items input").nth(2).fill(phone_three)
    page.get_by_role("button", name="Quitar teléfono 2").click()
    assert phone_status.inner_text() == "Teléfono 2 quitado."
    assert page.evaluate("document.activeElement?.id === 'Input_Phones_1'")
    phone_inputs = page.locator("#phone-items input")
    assert phone_inputs.count() == 2
    assert phone_inputs.nth(1).get_attribute("name") == "Input.Phones[1]"
    assert phone_inputs.nth(1).input_value() == "900000003"

    page.get_by_role("button", name="Agregar correo").click()
    email_status = page.locator('section[aria-labelledby="emails-title"] [data-contact-status]')
    assert email_status.inner_text() == "Correo 2 agregado."
    page.locator("#email-items input").nth(1).fill(email_two)
    page.get_by_role("button", name="Agregar correo").click()
    assert email_status.inner_text() == "Correo 3 agregado."
    page.locator("#email-items input").nth(2).fill(email_three)
    page.get_by_role("button", name="Quitar correo 2").click()
    assert email_status.inner_text() == "Correo 2 quitado."
    email_inputs = page.locator("#email-items input")
    assert email_inputs.count() == 2
    assert email_inputs.nth(1).get_attribute("name") == "Input.Emails[1]"
    assert email_inputs.nth(1).input_value() == "tres@example.test"
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")

    photo_input = page.locator('input[type="file"]')
    photo_status = page.locator("[data-photo-status]")
    assert photo_status.inner_text() == "Aún no se ha seleccionado una foto."
    assert photo_input.get_attribute("required") is not None
    photo_input.evaluate("(input) => input.removeAttribute('required')")
    page.get_by_role("button", name="Guardar contacto").click()
    page.wait_for_load_state("networkidle")
    assert page.get_by_text("El DNI debe tener ocho dígitos del 0 al 9.").is_visible()
    photo_error = page.locator("#Input_Photo-error")
    assert photo_error.is_visible() and photo_error.inner_text().strip()
    assert page.get_by_label("Nombres").input_value() == "Prueba"
    assert page.locator("#phone-items input").nth(1).input_value() == "900000003"
    assert page.locator("#email-items input").nth(1).input_value() == "tres@example.test"

    page.locator("#phone-items input").nth(1).fill("800000003")
    page.locator('input[type="file"]').set_input_files(
        {"name": "foto.jpg", "mimeType": "image/jpeg", "buffer": b"not a JPEG"}
    )
    page.get_by_role("button", name="Guardar contacto").click()
    page.wait_for_load_state("networkidle")
    phone_error = page.locator("#Input_Phones_1-error")
    assert phone_error.is_visible()
    assert "móvil peruano" in phone_error.inner_text()
    assert page.locator("#Input_Photo-error").is_visible()
    assert photo_status.inner_text() == "Aún no se ha seleccionado una foto."
    assert page.locator("#phone-items input").nth(1).input_value() == "800000003"

    page.locator("#phone-items input").nth(1).fill("900000003")
    page.get_by_label("DNI").fill(test_dni)
    page.locator('input[type="file"]').set_input_files(
        {"name": "foto.png", "mimeType": "image/png", "buffer": photo_one}
    )
    assert photo_status.inner_text() == "Archivo seleccionado. El servidor comprobará el formato y el tamaño al guardar."
    page.get_by_role("button", name="Guardar contacto").click()
    page.wait_for_load_state("networkidle")
    if "/Contacts/Details/" not in page.url:
        print("Form errors:", page.locator(".field-validation-error").all_text_contents())
        print("Form state:", page.locator(".contact-form").inner_text())
    assert "/Contacts/Details/" in page.url, page.url
    contact_id = page.url.rsplit("/", 1)[-1]
    assert page.get_by_role("heading", name="Prueba Directorio").is_visible()
    assert page.get_by_text(phone_one).is_visible()
    assert page.get_by_text(phone_three).is_visible()
    assert page.get_by_text(email_one).is_visible()
    assert page.get_by_text(email_three).is_visible()
    photo_url = f"{base_url}/Contacts/Photo/{contact_id}"
    photo_response = context.request.get(photo_url)
    assert photo_response.status == 200
    assert photo_response.headers.get("content-type", "").startswith("image/png")
    assert "no-store" in photo_response.headers.get("cache-control", "")
    stored_photo_one = photo_response.body()
    contact_photo = page.locator("img.contact-photo")
    assert contact_photo.is_visible()
    assert contact_photo.evaluate("(img) => img.complete && img.naturalWidth > 0")
    if screenshot_path := os.environ.get("HNC_TEST_SCREENSHOT"):
        page.screenshot(path=screenshot_path, full_page=True)

    page.goto(f"{base_url}/Contacts/Create")
    page.wait_for_load_state("networkidle")
    page.get_by_label("Nombres").fill("Prueba Coincidencia")
    page.get_by_label("Apellidos").fill("Compartida")
    page.get_by_label("DNI").fill(test_dni_two)
    page.get_by_label("Tipo de contacto").select_option("Both")
    page.locator("#phone-items input").nth(0).fill("+51900000001")
    page.locator("#email-items input").nth(0).fill("UNO@example.test")
    other_phone = "900000009"
    other_email = "solo-otra-ficha@example.test"
    page.get_by_role("button", name="Agregar teléfono").click()
    page.locator("#phone-items input").nth(1).fill(other_phone)
    page.get_by_role("button", name="Agregar correo").click()
    page.locator("#email-items input").nth(1).fill(other_email)
    page.locator('input[type="file"]').set_input_files(
        {"name": "foto.png", "mimeType": "image/png", "buffer": photo_two}
    )
    page.get_by_role("button", name="Guardar contacto").click()
    page.wait_for_load_state("networkidle")
    assert "/Contacts/Details/" in page.url, page.url
    other_contact_id = page.url.rsplit("/", 1)[-1]
    warning = page.locator(".shared-media-warning")
    assert warning.is_visible()
    warning_text = warning.inner_text()
    assert "también aparecen en otra ficha" in warning_text
    assert "Prueba Directorio" not in warning_text
    assert "900000001" not in warning_text
    assert "UNO@example.test" not in warning_text

    page.goto(f"{base_url}/Contacts/Details/{contact_id}")
    page.wait_for_load_state("networkidle")
    warning = page.locator(".shared-media-warning")
    assert warning.is_visible()
    detail = page.locator("main")
    for phone in (phone_one, phone_three):
        assert detail.get_by_role("link", name=phone, exact=True).get_attribute("href") == f"tel:{phone}"
    for email in (email_one, email_three):
        assert detail.get_by_role("link", name=email, exact=True).get_attribute("href") == f"mailto:{email}"
    detail_html = detail.inner_html()
    for other_value in ("Prueba Coincidencia", test_dni_two, other_phone, other_email):
        assert other_value not in detail_html
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")

    page.goto(f"{base_url}/Contacts/Edit/{contact_id}")
    page.wait_for_load_state("networkidle")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")
    assert page.get_by_label("Nombres").input_value() == "Prueba"
    assert page.locator("#phone-items input").nth(1).input_value() == phone_three
    assert page.locator("#email-items input").nth(1).input_value() == email_three
    edit_photo_status = page.locator("[data-photo-status]")
    assert edit_photo_status.inner_text() == "La foto actual se conservará."
    photo_preview = page.locator("img.photo-preview-image")
    assert photo_preview.is_visible()
    assert photo_preview.evaluate("(img) => img.complete && img.naturalWidth > 0")
    page.get_by_role("button", name="Agregar teléfono").click()
    page.locator("#phone-items input").nth(2).fill(phone_edit)
    page.get_by_role("button", name="Quitar teléfono 2").click()
    assert page.locator("#phone-items input").nth(1).input_value() == phone_edit
    page.get_by_role("button", name="Agregar correo").click()
    page.locator("#email-items input").nth(2).fill(email_edit)
    page.get_by_role("button", name="Quitar correo 2").click()
    assert page.locator("#email-items input").nth(1).input_value() == email_edit
    page.get_by_role("button", name="Guardar cambios").click()
    page.wait_for_load_state("networkidle")
    assert "/Contacts/Details/" in page.url, page.url
    assert page.get_by_text(phone_one).is_visible()
    assert page.get_by_text(phone_edit).is_visible()
    assert page.get_by_text(email_one).is_visible()
    assert page.get_by_text(email_edit).is_visible()
    assert context.request.get(photo_url).body() == stored_photo_one

    page.goto(f"{base_url}/Audit")
    page.wait_for_load_state("networkidle")
    audit_rows = page.locator(".directory-table tbody tr")
    assert audit_rows.count() == 3
    assert audit_rows.nth(0).locator("td[data-label='Acción']").inner_text() == "Edición"
    audit_text = page.locator(".directory-table").inner_text()
    assert "Prueba Directorio" not in audit_text
    assert test_dni not in audit_text
    assert email_one not in audit_text

    page.goto(f"{base_url}/Contacts/Edit/{contact_id}")
    page.wait_for_load_state("networkidle")
    page.locator('input[type="file"]').set_input_files(
        {"name": "reemplazo.png", "mimeType": "image/png", "buffer": photo_two}
    )
    page.wait_for_function("document.querySelector('img.photo-preview-image').complete && document.querySelector('img.photo-preview-image').naturalWidth > 0")
    assert edit_photo_status.inner_text() == "Archivo seleccionado. El servidor comprobará el formato y el tamaño al guardar."
    page.locator('input[type="file"]').set_input_files([])
    assert edit_photo_status.inner_text() == "La foto actual se conservará."
    assert page.locator("img.photo-preview-image").get_attribute("src").endswith(f"/Contacts/Photo/{contact_id}")
    page.locator('input[type="file"]').set_input_files(
        {"name": "reemplazo.png", "mimeType": "image/png", "buffer": photo_two}
    )
    page.wait_for_function("document.querySelector('img.photo-preview-image').complete && document.querySelector('img.photo-preview-image').naturalWidth > 0")
    page.get_by_role("button", name="Guardar cambios").click()
    page.wait_for_load_state("networkidle")
    replaced_photo_response = context.request.get(photo_url)
    assert replaced_photo_response.status == 200
    assert replaced_photo_response.body() != stored_photo_one
    assert page.locator("img.contact-photo").evaluate("(img) => img.complete && img.naturalWidth > 0")

    page.goto(f"{base_url}/Contacts?q={test_dni}&category=Both")
    page.wait_for_load_state("networkidle")
    assert page.get_by_text("Prueba Directorio").is_visible()
    assert page.get_by_label("Tipo de contacto").input_value() == "Both"

    page.set_viewport_size({"width": 390, "height": 844})
    page.reload()
    page.wait_for_load_state("networkidle")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")

    page.goto(f"{base_url}/Contacts/Delete/{other_contact_id}")
    page.wait_for_load_state("networkidle")
    page.get_by_role("button", name="Eliminar contacto").click()
    page.wait_for_load_state("networkidle")
    assert page.url.endswith("/Contacts")
    assert context.request.get(f"{base_url}/Contacts/Details/{other_contact_id}").status == 404
    page.goto(f"{base_url}/Audit")
    page.wait_for_load_state("networkidle")
    audit_rows = page.locator(".directory-table tbody tr")
    assert audit_rows.count() == 5
    assert audit_rows.nth(0).locator("td[data-label='Acción']").inner_text() == "Baja"
    audit_text = page.locator(".directory-table").inner_text()
    assert f"Ficha #{other_contact_id}" in audit_text
    assert "Prueba Coincidencia" not in audit_text
    assert test_dni_two not in audit_text
    assert "+51900000001" not in audit_text
    assert "UNO@example.test" not in audit_text
    page.set_viewport_size({"width": 360, "height": 800})
    page.reload()
    page.wait_for_load_state("networkidle")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")

    page.goto(f"{base_url}/Contacts/Details/{contact_id}")
    page.wait_for_load_state("networkidle")
    assert page.locator(".shared-media-warning").count() == 0
    page.goto(f"{base_url}/Contacts/Delete/{contact_id}")
    page.wait_for_load_state("networkidle")
    assert page.get_by_role("heading", name="Eliminar contacto").is_visible()
    assert page.get_by_text("¿Quieres eliminar la ficha de Prueba Directorio?").is_visible()
    assert page.get_by_text(
        "También se eliminarán sus teléfonos, correos y fotografía. Esta acción no se puede deshacer."
    ).is_visible()
    assert context.request.post(f"{base_url}/Contacts/Delete/{contact_id}", data={}).status == 400
    assert context.request.get(f"{base_url}/Contacts/Details/{contact_id}").status == 200

    # Add enough successful edits to cross the 50-row audit page boundary.
    edit_url = f"{base_url}/Contacts/Edit/{contact_id}"
    delete_form = page.locator(".confirmation-page form")
    token = delete_form.locator('input[name="__RequestVerificationToken"]').get_attribute("value")
    edit_form = {
        "__RequestVerificationToken": token,
        "Input.FirstNames": "Prueba",
        "Input.LastNames": "Directorio",
        "Input.Dni": test_dni,
        "Input.Category": "Both",
        "Input.Phones[0]": phone_one,
        "Input.Phones[1]": phone_edit,
        "Input.Emails[0]": email_one,
        "Input.Emails[1]": email_edit,
    }
    for _ in range(45):
        response = context.request.post(edit_url, form=edit_form, max_redirects=0)
        assert response.status == 302
        assert response.headers["location"] == f"/Contacts/Details/{contact_id}"
        response.dispose()

    page.get_by_role("button", name="Eliminar contacto").click()
    page.wait_for_load_state("networkidle")
    assert page.url.endswith("/Contacts")
    assert page.get_by_role("status").get_by_text("Contacto eliminado.").is_visible()
    assert context.request.get(f"{base_url}/Contacts/Details/{contact_id}").status == 404
    assert context.request.get(photo_url).status == 404

    page.goto(f"{base_url}/Audit", wait_until="networkidle")
    assert audit_rows.count() == 50
    latest = audit_rows.first
    assert latest.locator("td[data-label='Acción']").inner_text() == "Baja"
    assert latest.locator("td[data-label='Referencia de ficha']").inner_text() == f"Ficha #{contact_id}"
    assert latest.locator("time").get_attribute("datetime").endswith("Z")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")
    next_page = page.get_by_role("link", name="Siguiente", exact=True)
    next_page.focus()
    next_page.press("Enter")
    page.wait_for_url(f"{base_url}/Audit?p=2")
    assert audit_rows.count() == 1
    assert audit_rows.first.locator("td[data-label='Acción']").inner_text() == "Alta"
    assert audit_rows.first.locator("td[data-label='Referencia de ficha']").inner_text() == f"Ficha #{contact_id}"
    assert page.get_by_role("link", name="Siguiente", exact=True).count() == 0
    previous_page = page.get_by_role("link", name="Anterior", exact=True)
    previous_page.focus()
    previous_page.press("Enter")
    page.wait_for_url(f"{base_url}/Audit?p=1")
    assert audit_rows.count() == 50

    assert not page_errors, "Browser raised JavaScript page errors."
    print("Browser checks passed: auth redirects, protected photo/audit routes, privacy-safe shared-media notice, audit ordering and deleted-contact history, HTTP routes, anti-forgery, CRUD, media reindexing, photo flows, validation, search/filter, mobile layout.")
    browser.close()
