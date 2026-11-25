const ws = new WebSocket(`ws://${location.host}/ws`)
const statusEl = document.getElementById('status');

ws.onopen = () => {
  statusEl.innerText = "CONNECTED";
}

ws.onclose = () => {
  statusEl.innerText = "DISCONNECTED";
}

const send = (msg) => {
  if (ws.readyState == WebSocket.OPEN){
    ws.send(msg);
  }
};

function setupJoystick(stickEl, onMove) {
  const knob = stickEl.querySelector('.joystick-knob');
  let activePointerId = null;

  const updatePosition = (clientX, clientY) => {
    const rect = stickEl.getBoundingClientRect();
    const radius = rect.width / 2;
    const maxTravel = radius * 0.55; // Keeps knob inside the outer ring

    // Offset from center
    let dx = clientX - (rect.left + radius);
    let dy = clientY - (rect.top + radius);

    // Clamp distance to circular boundary
    const distance = Math.hypot(dx, dy);
    if (distance > maxTravel) {
      const angle = Math.atan2(dy, dx);
      dx = Math.cos(angle) * maxTravel;
      dy = Math.sin(angle) * maxTravel;
    }

    knob.style.transform = `translate(${dx}px, ${dy}px)`;

    // Normalized output (-1 to 1)
    onMove({
      x: +(dx / maxTravel).toFixed(2),
      y: +(-dy / maxTravel).toFixed(2)
    });
  };

  stickEl.addEventListener('pointerdown', (e) => {
    if (activePointerId !== null) return;
    activePointerId = e.pointerId;
    stickEl.setPointerCapture(e.pointerId);
    knob.style.transition = 'none';
    updatePosition(e.clientX, e.clientY);
  });

  stickEl.addEventListener('pointermove', (e) => {
    if (e.pointerId !== activePointerId) return;
    updatePosition(e.clientX, e.clientY);
  });

  const reset = (e) => {
    if (e.pointerId !== activePointerId) return;
    activePointerId = null;
    knob.style.transition = 'transform 0.12s ease-out';
    knob.style.transform = 'translate(0px, 0px)';
    onMove({ x: 0, y: 0 });
  };

  stickEl.addEventListener('pointerup', reset);
  stickEl.addEventListener('pointercancel', reset);
}

document.querySelectorAll('.button').forEach(btn => {
    const code = btn.dataset.btn;

    const press = (e) => {
        e.preventDefault();
        btn.setPointerCapture(e.pointerId);
        btn.classList.add('active');

        send(`B:${code}:1`);
    }

    const release = () => {
        if (!btn.classList.contains('active')) return;
        btn.classList.remove('active');

        send(`B:${code}:0`);
    }

    btn.addEventListener('pointerdown', press);
    btn.addEventListener('pointerup', release);
    btn.addEventListener('pointercancel', release);
    btn.addEventListener('pointerleave', release);
})

document.querySelectorAll('.joystick').forEach(jst => {
    const code = jst.dataset.jst;

    setupJoystick(jst, ({ x, y }) => {
        send(`J:${code}:${x}:${y}`);
    });
});