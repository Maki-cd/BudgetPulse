"""Run against the dedicated local verification instance. Uses only Python's standard library."""
import re
import secrets
from html import unescape
from http.cookiejar import CookieJar
from urllib.error import HTTPError
from urllib.parse import urlencode
from urllib.request import build_opener, HTTPCookieProcessor

BASE = "http://127.0.0.1:5198"
LOGIN = "/Identity/Account/Login"
REGISTER = "/Identity/Account/Register"
LOGOUT = "/Identity/Account/Logout"


class Browser:
    def __init__(self):
        self.client = build_opener(HTTPCookieProcessor(CookieJar()))

    def request(self, path, fields=None, status=200):
        data = None if fields is None else urlencode(fields).encode()
        try:
            response = self.client.open(BASE + path, data, timeout=30)
        except HTTPError as error:
            response = error
        with response:
            body = response.read().decode()
            assert response.status == status, (path, response.status, status)
            return body, response.geturl()

    def token(self, path):
        body, _ = self.request(path)
        return unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', body)[1])

    def post(self, path, fields, token_page=None, status=200):
        return self.request(path, dict(fields, __RequestVerificationToken=self.token(token_page or path)), status)

    def register(self, email, password):
        return self.post(REGISTER, {"Input.Email": email, "Input.Password": password,
                                    "Input.ConfirmPassword": password})


def record_id(browser, resource, unique):
    table, _ = browser.request("/" + resource)
    row = next(row for row in table.split("</tr>") if unique in row)
    return int(re.search(r"/Details/(\d+)", row)[1])


def run():
    a, b = Browser(), Browser()
    password = secrets.token_urlsafe(18) + "aA1!"
    email = secrets.token_hex(8) + "@example.test"
    assert LOGIN in a.request("/Dashboard")[1]
    assert REGISTER in a.register("invalid", "weak")[1]
    assert REGISTER not in a.register(email, password)[1]
    assert REGISTER in b.register(email, password)[1]
    assert REGISTER not in b.register(secrets.token_hex(8) + "@example.test", password)[1]
    a.post(LOGOUT, {}, "/")
    assert LOGIN in a.request("/Dashboard")[1]
    assert LOGIN in a.post(LOGIN, {"Input.Email": email, "Input.Password": "incorrect"})[1]
    assert LOGIN not in a.post(LOGIN, {"Input.Email": email, "Input.Password": password})[1]
    print("PASS registration, duplicate registration, login, logout and authentication challenge")

    dashboard = "/Dashboard?period=2026-06"
    assert "Unavailable" in a.request(dashboard)[0]
    a.request("/Categories/Create", {"Name": "No token", "Type": "Expense"}, 400)
    unique = "Supplies"
    form = {"Name": unique, "Type": "Expense"}
    assert "Create" in a.post("/Categories/Create", dict(form, Type="Other"))[1]
    a.post("/Categories/Create", form)
    category = record_id(a, "Categories", unique)
    category_url = "/Categories/Details/" + str(category)
    b.request(category_url, status=404)
    assert unique not in b.request("/Categories")[0]
    a.post("/Categories/Edit/" + str(category), dict(form, Name="Materials"))
    assert "Materials" in a.request(category_url)[0]

    budget = dict(CategoryId=category, Month=6, Year=2026, LimitAmount="100.50")
    assert "Create" in a.post("/MonthlyBudgets/Create", dict(budget, Month=13))[1]
    a.post("/MonthlyBudgets/Create", budget)
    bid = record_id(a, "MonthlyBudgets", "Materials")
    assert "already has a budget" in a.post("/MonthlyBudgets/Create", budget)[0]
    edit_budget = "/MonthlyBudgets/Edit/" + str(bid)
    b.post(edit_budget, budget, "/MonthlyBudgets/Create", 404)
    a.post(edit_budget, dict(budget, LimitAmount="110.50"))
    assert "110.50" in a.request("/MonthlyBudgets/Details/" + str(bid))[0]

    tx = dict(CategoryId=category, Date="2026-06-30", PaymentMethod="Cash", Amount="12.34", Notes="Books")
    assert "Create" in a.post("/Transactions/Create", dict(tx, Amount="1.234"))[1]
    assert "available category" in b.post("/Transactions/Create", tx)[0]
    a.post("/Transactions/Create", tx)
    tid = record_id(a, "Transactions", "Books")
    delete_tx = "/Transactions/Delete/" + str(tid)
    b.post(delete_tx, {}, "/Transactions/Create", 404)
    a.post("/Transactions/Edit/" + str(tid), dict(tx, Amount="13.34"))
    assert "13.34" in a.request("/Transactions/Details/" + str(tid))[0]
    salary = record_id(a, "Categories", "Allowance / Salary")
    a.post("/Transactions/Create", dict(tx, CategoryId=salary, Amount="200.01", Notes="Income"))
    a.post("/Transactions/Create", dict(tx, Date="2026-07-01", Amount="90.00", Notes="Next month"))
    summary = a.request(dashboard)[0]
    for value in ("200.01", "13.34", "186.67", "97.16", "12.1", "Materials"):
        assert value in summary, value
    assert "90.00" not in summary
    assert "90.00" in a.request("/Dashboard?period=2026-07")[0]
    assert "in use" in a.post("/Categories/Delete/" + str(category), {})[0]
    for resource in ("Categories", "MonthlyBudgets", "Transactions"):
        a.request("/" + resource + "/Details/2147483647", status=404)
    a.post(delete_tx, {})
    a.post("/Transactions/Delete/" + str(record_id(a, "Transactions", "Next month")), {})
    a.post("/MonthlyBudgets/Delete/" + str(bid), {})
    a.post("/Categories/Delete/" + str(category), {})
    a.request(category_url, status=404)
    a.request("/MonthlyBudgets/Details/" + str(bid), status=404)
    a.request("/Transactions/Details/" + str(tid), status=404)
    print("PASS CRUD, validation, ownership, antiforgery, restricted deletes and decimal monthly summaries")


if __name__ == "__main__":
    run()
