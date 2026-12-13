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

        for name in ("Taller Horizonte", "Estudio Brújula"):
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
            assert db.execute("SELECT COUNT(*) FROM Contacts").fetchone() == (19,)
            assert db.execute("SELECT LastNames FROM Contacts WHERE Dni = '00000001'").fetchone() == ("Cambio local",)
            assert db.execute("SELECT COUNT(*) FROM AspNetUsers").fetchone() == (1,)

        assert hashlib.sha256(regular.read_bytes()).digest() == regular_hash
    print("Demo verificada: 20 fichas, medios, fotos, coincidencias, aislamiento, idempotencia y acceso Chromium.")


if __name__ == "__main__":
    main()
