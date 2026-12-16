/* ---------- Homepage animals and footer ---------- */

document.addEventListener("DOMContentLoaded", () => {
    const dog = document.querySelector(".home-dog-fixed");
    const cat = document.querySelector(".home-cat-fixed");
    const footer = document.querySelector(".app-footer");

    if (!dog || !cat || !footer) {
        return;
    }

    let updateScheduled = false;

    function updateAnimalPositions() {
        const footerTop = footer.getBoundingClientRect().top;

        // How much of the footer has entered the viewport.
        const offset = Math.max(0, window.innerHeight - footerTop
        );

        // Both animals rise together.
        document.documentElement.style.setProperty("--animal-footer-offset", `${offset}px`);

        updateScheduled = false;
    }

    function scheduleUpdate() {
        if (updateScheduled) {
            return;
        }

        updateScheduled = true;

        window.requestAnimationFrame(updateAnimalPositions);
    }

    window.addEventListener("scroll", scheduleUpdate, {
        passive: true
    });

    window.addEventListener("resize", scheduleUpdate);

    // Position the animals correctly on initial page load.
    scheduleUpdate();
});