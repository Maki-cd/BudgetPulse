// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// The document receives submit after form-level client validation has run.
document.addEventListener("submit", event => {
    const form = event.target;
    if (event.defaultPrevented || form.method.toLowerCase() !== "post") return;
    if (form.dataset.submitting === "true") {
        event.preventDefault();
        return;
    }
    form.dataset.submitting = "true";
});

window.addEventListener("pageshow", () => {
    document.querySelectorAll("form[data-submitting]").forEach(form => delete form.dataset.submitting);
});

document.querySelectorAll(".table-responsive").forEach(panel => {
    const table = panel.querySelector("table");
    if (!table) return;
    const headers = Array.from(table.tHead.rows[0].cells, cell => cell.textContent.trim());
    const rows = Array.from(table.tBodies[0].rows);
    for (const row of rows) {
        Array.from(row.cells).forEach((cell, index) => cell.dataset.label = headers[index]);
        row.querySelectorAll("a").forEach(link => {
            link.setAttribute("aria-label", link.textContent + " · " + row.cells[0].textContent.trim());
        });
    }
    table.classList.add("adaptive");
    if (rows.length < 2) return;
    const search = document.createElement("input");
    search.type = "search";
    search.className = "form-control editor";
    search.placeholder = "Search " + document.querySelector("h1").textContent.toLowerCase();
    search.setAttribute("aria-label", search.placeholder);
    const count = document.createElement("div");
    count.setAttribute("role", "status");
    panel.before(search, count);
    function filterRows() {
        const query = search.value.trim().toLocaleLowerCase();
        let matches = 0;
        for (const row of rows) {
            row.hidden = !Array.from(row.cells).some(cell =>
                cell.dataset.label !== "Actions" && cell.textContent.toLocaleLowerCase().includes(query));
            if (!row.hidden) matches++;
        }
        count.textContent = !query ? "" : matches ? matches + " of " + rows.length + " shown" :
            "No matches. Clear the search to see all records.";
    }
    search.addEventListener("input", filterRows);
    window.addEventListener("pageshow", filterRows);
});

document.querySelectorAll("form.editor").forEach(form => {
    const initial = new URLSearchParams(new FormData(form)).toString();
    window.addEventListener("beforeunload", event => {
        if (!form.dataset.submitting && initial !== new URLSearchParams(new FormData(form)).toString()) {
            event.preventDefault();
            event.returnValue = true;
        }
    });
});
