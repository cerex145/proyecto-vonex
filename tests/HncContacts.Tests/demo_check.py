"""Build HncContacts.csproj first. The check needs Chromium and a free local port 7267."""

from contextlib import closing, contextmanager
import hashlib
import os
from pathlib import Path
import re
from secrets import token_urlsafe
import socket
import sqlite3
import ssl
import subprocess
from tempfile import TemporaryDirectory
from time import sleep
from urllib.error import URLError
from urllib.parse import parse_qs, urlsplit
from urllib.request import urlopen

from playwright.sync_api import Error, expect, sync_playwright


PROJECT = Path(__file__).resolve().parents[2]
DLL = PROJECT / "bin" / "Debug" / "net10.0" / "HncContacts.dll"
DOTNET = os.environ.get("HNC_TEST_DOTNET", "dotnet")
BASE_URL = "https://localhost:7267"
LOGIN = "/Identity/Account/Login"
EMAIL = "demo-check@example.test"


@contextmanager
def connect(path):
    with closing(sqlite3.connect(path)) as db, db:
        yield db


def run_cli(*arguments, env, password=None, expected_code=0):
    result = subprocess.run(
        [DOTNET, "run", "--project", "HncContacts.csproj", "--no-build", "--no-launch-profile", "--", *arguments],
        cwd=PROJECT,
        env=env,
        input=f"{password}\n{password}\n" if password else None,
        text=True,
        capture_output=True,
        check=False,
    )
    assert result.returncode == expected_code, f"El comando {arguments[0]} terminó con {result.returncode}"


def demo_inventory(database):
    contacts = database.execute(
        "SELECT Id, Dni, FirstNames, LastNames, Category FROM Contacts ORDER BY Id"
    ).fetchall()
    assert len(contacts) == 20
    assert {row[4] for row in contacts} == {1, 2, 3}
    assert all(re.fullmatch("[0-9]{8}", row[1]) for row in contacts)

    phones = database.execute(
        "SELECT ContactId, Number, NormalizedNumber FROM ContactPhones ORDER BY Id"
    ).fetchall()
    emails = database.execute(
        "SELECT ContactId, Address, NormalizedAddress FROM ContactEmails ORDER BY Id"
    ).fetchall()
    photos = database.execute("SELECT ContactId, ContentType, Content FROM ContactPhotos ORDER BY ContactId").fetchall()
    contact_ids = {row[0] for row in contacts}
    assert {row[0] for row in phones} == {row[0] for row in emails} == {row[0] for row in photos} == contact_ids
    assert len(phones) > len(contact_ids) and len(emails) > len(contact_ids)
    assert all(re.fullmatch(r"\+519[0-9]{8}", number) and shown.removeprefix("+51") == number[3:]
               for _, shown, number in phones)
    assert all(shown.lower() == normalized and normalized.endswith(".test") for _, shown, normalized in emails)
    assert {kind for _, kind, _ in photos} == {"image/png", "image/jpeg"}
    assert all(content.startswith(b"\x89PNG\r\n\x1a\n" if kind == "image/png" else b"\xff\xd8")
               and len(content) <= 5 * 1024 * 1024 for _, kind, content in photos)

    for table, column in (("ContactPhones", "NormalizedNumber"), ("ContactEmails", "NormalizedAddress")):
        matches = database.execute(
            f"SELECT {column}, COUNT(DISTINCT ContactId) FROM {table} GROUP BY {column} HAVING COUNT(DISTINCT ContactId) > 1"
        ).fetchall()
        assert len(matches) == 1 and matches[0][1] == 2
    assert database.execute("SELECT COUNT(*) FROM AuditEvents").fetchone() == (0,)
    return contacts, phones, emails, photos


def add_pagination_fixtures(database):
    for index in range(1, 26):
        cursor = database.execute(
            "INSERT INTO Contacts (Dni, FirstNames, LastNames, Category) VALUES (?, ?, ?, ?)",
            (f"1000{index:04}", "Contacto de prueba", f"Paginacion {index:02}", 1),
        )
        contact_id = cursor.lastrowid
        database.execute(
            "INSERT INTO ContactPhones (ContactId, Number, NormalizedNumber) VALUES (?, ?, ?)",
            (contact_id, "912345678", "+51912345678"),
        )
        email = f"contacto-{index}@example.test"
        database.execute(
            "INSERT INTO ContactEmails (ContactId, Address, NormalizedAddress) VALUES (?, ?, ?)",
            (contact_id, email, email),
        )


def check_browser(password):
    with sync_playwright() as playwright, playwright.chromium.launch(headless=True) as browser:
        page = browser.new_page(ignore_https_errors=True)
        page.goto(BASE_URL + "/Contacts", wait_until="networkidle")
        expect(page).to_have_url(re.compile(re.escape(BASE_URL + LOGIN)))
        page.get_by_label("Correo", exact=True).fill(EMAIL)
        try:
            page.get_by_label("Contraseña", exact=True).fill(password)
        except Error:
            raise AssertionError("No se pudo completar la contraseña de la cuenta sintética.") from None
        page.get_by_role("button", name="Entrar", exact=True).click()
        expect(page).to_have_url(BASE_URL + "/Contacts")
        assert any(cookie["name"] == "__Host-HncContacts-Demo" for cookie in page.context.cookies())
        assert not any(cookie["name"] == "__Host-HncContacts" for cookie in page.context.cookies())
        expect(page.locator("tbody tr")).to_have_count(20)
        expect(page.locator(".directory-result-summary")).to_contain_text("Mostrando 1–20 de 45 fichas")
        assert page.evaluate("document.documentElement.scrollWidth <= document.documentElement.clientWidth")
        page.locator("tbody tr").filter(has_text="Taller Horizonte").get_by_role(
            "link", name="Editar", exact=True
        ).click()
        expect(page.get_by_role("heading", name="Editar contacto", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= document.documentElement.clientWidth")
        page.goto(BASE_URL + "/Contacts", wait_until="networkidle")
        expect(page.locator("tbody tr")).to_have_count(20)

        page.get_by_label("Buscar contactos", exact=True).fill("00000001")
        page.get_by_role("button", name="Buscar", exact=True).click()
        row = page.locator("tbody tr")
        expect(row).to_have_count(1)
        expect(row).to_contain_text("Taller Horizonte")
        page.get_by_role("link", name="Limpiar filtros", exact=True).click()
        expect(page.locator("tbody tr")).to_have_count(20)

        page.get_by_label("Buscar contactos", exact=True).fill("Taller Horizonte")
        page.get_by_role("button", name="Buscar", exact=True).click()
        expect(page.locator("tbody tr")).to_have_count(1)
        page.get_by_label("Buscar contactos", exact=True).fill("Contacto inexistente")
        page.get_by_role("button", name="Buscar", exact=True).click()
        expect(page.get_by_role("heading", name="No hay coincidencias")).to_be_visible()
        page.get_by_role("link", name="Limpiar filtros", exact=True).click()
        expect(page.locator("tbody tr")).to_have_count(20)

        page.get_by_label("Buscar contactos", exact=True).fill("Contacto de prueba")
        page.get_by_label("Tipo de contacto", exact=True).select_option(label="Cliente")
        page.get_by_role("button", name="Buscar", exact=True).click()
        expect(page.locator(".directory-result-summary")).to_contain_text("Mostrando 1–20 de 25 fichas")
        page.get_by_role("link", name="Siguiente", exact=True).click()
        query = parse_qs(urlsplit(page.url).query)
        assert query == {"p": ["2"], "q": ["Contacto de prueba"], "category": ["Client"]}
        expect(page.locator("tbody tr")).to_have_count(5)
        expect(page.locator(".directory-pagination-status")).to_contain_text("Página 2 de 2")

        page.set_viewport_size({"width": 360, "height": 800})
        assert page.evaluate("document.documentElement.scrollWidth <= document.documentElement.clientWidth")
        page.locator("tbody tr").first.get_by_role("link", name="Editar", exact=True).click()
        expect(page.get_by_role("heading", name="Editar contacto", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= document.documentElement.clientWidth")
        page.goto(
            BASE_URL + "/Contacts?p=2&q=Contacto%20de%20prueba&category=Client",
            wait_until="networkidle",
        )
        page.get_by_label("Buscar contactos", exact=True).fill("Contacto de prueba Paginacion 01")
        page.get_by_role("button", name="Buscar", exact=True).click()
        query = parse_qs(urlsplit(page.url).query)
        assert "p" not in query
        assert query == {"q": ["Contacto de prueba Paginacion 01"], "category": ["Client"]}
        expect(page.locator("tbody tr")).to_have_count(1)
        assert page.evaluate("document.documentElement.scrollWidth <= document.documentElement.clientWidth")

        for name in ("Taller Horizonte", "Estudio Brújula"):
            page.set_viewport_size({"width": 1365, "height": 900})
            page.goto(BASE_URL + "/Contacts", wait_until="networkidle")
            row = page.locator("tbody tr").filter(has_text=name)
            row.get_by_role("link", name="Ver", exact=True).click()
            expect(page.get_by_role("heading", name=name, exact=True)).to_be_visible()
            expect(page.get_by_text("Medios compartidos", exact=True)).to_be_visible()
            page.wait_for_function(
                """() => {
                    const image = document.querySelector("img.contact-photo");
                    return image?.complete && image.naturalWidth === 128;
                }"""
            )


def wait_for_server(process):
    for _ in range(100):
        if process.poll() is not None:
            raise AssertionError("El servidor de demo terminó antes de responder.")
        try:
            with urlopen(BASE_URL + LOGIN, context=ssl._create_unverified_context(), timeout=1) as response:
                assert response.status == 200
            return
        except URLError:
            sleep(0.2)
    raise AssertionError("La demo no respondió en el puerto 7267.")


def main():
    assert DLL.is_file(), "Compila HncContacts.csproj antes de ejecutar la prueba."
    with TemporaryDirectory(prefix="hnc-demo-check-") as temp:
        folder = Path(temp)
        regular = folder / "regular.db"
        with connect(regular) as db:
            db.execute("CREATE TABLE Sentinel (Value TEXT)")
            db.execute("INSERT INTO Sentinel VALUES ('base de trabajo independiente')")
        regular_hash = hashlib.sha256(regular.read_bytes()).digest()
        demo_root = folder / "isolated-demo"
        demo = demo_root / "HncContacts" / "Demo" / "hnc-demo.db"
        env = {
            **os.environ,
            "ConnectionStrings__DefaultConnection": f"Data Source={regular}",
            "HNC_DEMO_ROOT": str(demo_root),
        }

        run_cli("seed-demo", env={**env, "HNC_DEMO_ROOT": str(PROJECT)}, expected_code=1)
        run_cli("demo", env=env, expected_code=1)
        assert not demo.exists()
        run_cli("seed-demo", env=env)
        with connect(demo) as db:
            original = demo_inventory(db)
            assert db.execute("SELECT COUNT(*) FROM AspNetUsers").fetchone() == (0,)
        run_cli("seed-demo", env=env)
        with connect(demo) as db:
            assert demo_inventory(db) == original
            add_pagination_fixtures(db)

        password = "D9!" + token_urlsafe(24)
        run_cli("demo", "provision-user", EMAIL, env=env, password=password)
        with connect(demo) as db:
            assert db.execute(
                "SELECT EmailConfirmed, PasswordHash IS NOT NULL AND PasswordHash <> ? FROM AspNetUsers WHERE Email = ?",
                (password, EMAIL),
            ).fetchone() == (1, 1)

        with socket.socket() as port_probe:
            assert port_probe.connect_ex(("127.0.0.1", 7267)) != 0, "El puerto 7267 debe estar libre."
        with (folder / "demo.log").open("w", encoding="utf-8") as log:
            process = subprocess.Popen([DOTNET, DLL, "demo"], cwd=PROJECT, env=env, stdout=log, stderr=subprocess.STDOUT)
            try:
                wait_for_server(process)
                check_browser(password)
            finally:
                if process.poll() is None:
                    process.terminate()
                    process.wait(timeout=10)

        with connect(demo) as db:
            db.execute("PRAGMA foreign_keys = ON")
            db.execute("UPDATE Contacts SET LastNames = 'Cambio local' WHERE Dni = '00000001'")
            db.execute("DELETE FROM Contacts WHERE Dni = '00000020'")
        run_cli("seed-demo", env=env)
        with connect(demo) as db:
            assert db.execute("SELECT COUNT(*) FROM Contacts").fetchone() == (44,)
            assert db.execute("SELECT COUNT(*) FROM Contacts WHERE FirstNames = 'Contacto de prueba'").fetchone() == (25,)
            assert db.execute("SELECT LastNames FROM Contacts WHERE Dni = '00000001'").fetchone() == ("Cambio local",)
            assert db.execute("SELECT COUNT(*) FROM AspNetUsers").fetchone() == (1,)

        assert hashlib.sha256(regular.read_bytes()).digest() == regular_hash
    print("Demo verificada: 20 fichas, 25 fixtures temporales de paginación, búsqueda, filtros, edición móvil, aislamiento e idempotencia.")


if __name__ == "__main__":
    main()
