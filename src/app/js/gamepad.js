const joystick = document.getElementById("joystick");
const slider = document.getElementById("slider");

document.querySelectorAll("button").forEach(btn => {
    const code = btn.dataset.btn;

    const press = (e) => {
        e.preventDefault();
        btn.setPointerCapture(e.pointerId);
        btn.classList.add("active");
    }

    const release = () => {
        if (!btn.classList.contains("active")) return;
        btn.classList.remove("active");
    }

    btn.addEventListener("pointerdown", press);
    btn.addEventListener("pointerup", release);
    btn.addEventListener("pointercancel", release);
    btn.addEventListener("pointerleave", release);
})
