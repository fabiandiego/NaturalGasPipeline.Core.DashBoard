(() => {
    const key = "ngp-dashboard-language";
    const englishTitle = document.title;

    function apply(russian) {
        const language = russian ? "ru" : "en";
        document.documentElement.lang = language;
        document.title = russian ? "Калькуляторы магистральных газопроводов" : englishTitle;
        for (const text of document.querySelectorAll(".boot [lang], #blazor-error-ui [lang]")) {
            text.hidden = text.lang !== language;
        }
    }

    try {
        apply(localStorage.getItem(key) === "ru");
    } catch {
        apply(false);
    }

    window.dashboardLanguage = {
        isRussian: () => document.documentElement.lang === "ru",
        setRussian(russian) {
            apply(russian);
            try {
                localStorage.setItem(key, russian ? "ru" : "en");
            } catch {
                // The current page can still switch languages when storage is unavailable.
            }
        }
    };
})();
