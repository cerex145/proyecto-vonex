import os
from secrets import randbelow

from playwright.sync_api import sync_playwright


base_url = os.environ.get("HNC_TEST_BASE_URL", "https://localhost:7167")
test_email = os.environ["HNC_TEST_EMAIL"]
test_password = os.environ["HNC_TEST_PASSWORD"]
phone_one = "900000001"
phone_two = "+51900000002"
phone_three = "900000003"
phone_edit = "+51900000004"
email_one = "uno@example.test"
email_two = "dos@example.test"
email_three = "tres@example.test"
email_edit = "nuevo@example.test"
test_dni = str(10_000_000 + randbelow(90_000_000))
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
    }
    for path, expected_status in routes.items():
        response = page.goto(f"{base_url}{path}")
        assert response is not None and response.status == expected_status, (path, response.status if response else None)
        page.wait_for_load_state("networkidle")

    page.goto(f"{base_url}/Contacts/Create")
    page.wait_for_load_state("networkidle")
    assert page.locator("#phone-items input").count() == 1
    assert page.locator("#email-items input").count() == 1

    page.get_by_label("Nombres").fill("Prueba")
    page.get_by_label("Apellidos").fill("Directorio")
    page.get_by_label("DNI").fill("1")
    page.get_by_label("Tipo de contacto").select_option("Both")
    page.locator("#phone-items input").nth(0).fill(phone_one)
    page.locator("#email-items input").nth(0).fill(email_one)

    page.get_by_role("button", name="Agregar teléfono").click()
    page.locator("#phone-items input").nth(1).fill(phone_two)
    page.get_by_role("button", name="Agregar teléfono").click()
    page.locator("#phone-items input").nth(2).fill(phone_three)
    page.get_by_role("button", name="Quitar teléfono 2").click()
    phone_inputs = page.locator("#phone-items input")
    assert phone_inputs.count() == 2
    assert phone_inputs.nth(1).get_attribute("name") == "Input.Phones[1]"
    assert phone_inputs.nth(1).input_value() == "900000003"

    page.get_by_role("button", name="Agregar correo").click()
    page.locator("#email-items input").nth(1).fill(email_two)
    page.get_by_role("button", name="Agregar correo").click()
    page.locator("#email-items input").nth(2).fill(email_three)
    page.get_by_role("button", name="Quitar correo 2").click()
    email_inputs = page.locator("#email-items input")
    assert email_inputs.count() == 2
    assert email_inputs.nth(1).get_attribute("name") == "Input.Emails[1]"
    assert email_inputs.nth(1).input_value() == "tres@example.test"

    page.get_by_role("button", name="Guardar contacto").click()
    page.wait_for_load_state("networkidle")
    assert page.get_by_text("El DNI debe tener ocho dígitos del 0 al 9.").is_visible()
    assert page.get_by_label("Nombres").input_value() == "Prueba"
    assert page.locator("#phone-items input").nth(1).input_value() == "900000003"
    assert page.locator("#email-items input").nth(1).input_value() == "tres@example.test"

    page.locator("#phone-items input").nth(1).fill("800000003")
    page.get_by_role("button", name="Guardar contacto").click()
    page.wait_for_load_state("networkidle")
    phone_error = page.locator("#Input_Phones_1-error")
    assert phone_error.is_visible()
    assert "móvil peruano" in phone_error.inner_text()
    assert page.locator("#phone-items input").nth(1).input_value() == "800000003"

    page.locator("#phone-items input").nth(1).fill("900000003")
    page.get_by_label("DNI").fill(test_dni)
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

    page.goto(f"{base_url}/Contacts/Edit/{contact_id}")
    page.wait_for_load_state("networkidle")
    assert page.get_by_label("Nombres").input_value() == "Prueba"
    assert page.locator("#phone-items input").nth(1).input_value() == phone_three
    assert page.locator("#email-items input").nth(1).input_value() == email_three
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

    page.goto(f"{base_url}/Contacts?q={test_dni}&category=Both")
    page.wait_for_load_state("networkidle")
    assert page.get_by_text("Prueba Directorio").is_visible()
    assert page.get_by_label("Tipo de contacto").input_value() == "Both"

    page.set_viewport_size({"width": 390, "height": 844})
    page.reload()
    page.wait_for_load_state("networkidle")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")
    page.goto(f"{base_url}/Contacts/Delete/{contact_id}")
    page.wait_for_load_state("networkidle")
    assert page.get_by_role("heading", name="Eliminar contacto").is_visible()
    assert page.get_by_text("¿Quieres eliminar la ficha de Prueba Directorio?").is_visible()
    assert context.request.post(f"{base_url}/Contacts/Delete/{contact_id}", data={}).status == 400
    assert context.request.get(f"{base_url}/Contacts/Details/{contact_id}").status == 200

    page.get_by_role("button", name="Eliminar contacto").click()
    page.wait_for_load_state("networkidle")
    assert page.url.endswith("/Contacts")
    assert page.get_by_role("status").get_by_text("Contacto eliminado.").is_visible()
    assert context.request.get(f"{base_url}/Contacts/Details/{contact_id}").status == 404

    assert not page_errors, "Browser raised JavaScript page errors."
    print("Browser checks passed: auth redirect, HTTP routes, anti-forgery, CRUD, media reindexing, validation, search/filter, mobile layout.")
    browser.close()
