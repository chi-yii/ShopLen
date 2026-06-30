document.addEventListener("DOMContentLoaded", function () {
    const btn = document.getElementById("toggleAdminThemeBtn");
    const text = document.getElementById("adminThemeText");

    if (!btn) return;

    btn.addEventListener("click", function () {
        document.body.classList.toggle("admin-dark");

        const isDark = document.body.classList.contains("admin-dark");

        if (isDark) {
            localStorage.setItem("adminTheme", "dark");
            if (text) text.innerText = "Light mode";
        } else {
            localStorage.setItem("adminTheme", "light");
            if (text) text.innerText = "Dark mode";
        }
    });

    // load lại trạng thái
    if (localStorage.getItem("adminTheme") === "dark") {
        document.body.classList.add("admin-dark");
        if (text) text.innerText = "Light mode";
    }
});