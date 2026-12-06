function getDeviceId() {
  let id = localStorage.getItem("device_ws_id");
  if (!id) {
    id = (typeof crypto !== "undefined" && crypto.randomUUID)
      ? crypto.randomUUID()
      : `${Date.now()}-${Math.random().toString(36).slice(2, 11)}`;
    localStorage.setItem("device_ws_id", id);
  }
  return id;
}

const conType = document.body.dataset.conType; 

const deviceId = getDeviceId();

const ws = new WebSocket(`ws://${location.host}/ws/${deviceId}?conType=${conType}`)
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

const activePointers = new Set();
const lockedPointers = new Set();

const releasers = []; 

const releaseAll = () => {
  releasers.forEach(fn => fn());
  activePointers.clear();
  lockedPointers.clear();
};

window.addEventListener('blur', releaseAll);
window.addEventListener('pagehide', releaseAll);
document.addEventListener('visibilitychange', () => {
  if (document.hidden) releaseAll();
});

const isFreePointer = (id) =>
  !lockedPointers.has(id);

window.addEventListener("pointerdown", (e) => {
  activePointers.add(e.pointerId);

  if (lockedPointers.has(e.pointerId) ||
      e.target.closest(".trigger-holder, .joystick")
      ) return;

  if (e.target.hasPointerCapture(e.pointerId)) {
    e.target.releasePointerCapture(e.pointerId);
  }
});

const remPointer = (e) => {
  activePointers.delete(e.pointerId);
  lockedPointers.delete(e.pointerId);
}

window.addEventListener("pointerup", remPointer);

window.addEventListener("pointercancel", remPointer);

function setupTrigger(triggerEl, onHeld) {
  const trigger = triggerEl.querySelector('.trigger');
   let activePointerId = null;

    const updateHeight = (clientY) => {
      const rect = triggerEl.getBoundingClientRect();
      const maxTravel = rect.height;

      let y = clientY - rect.top;

      if (y > maxTravel) {
        y = maxTravel;
      } else if (y < 0) {
        y = 0;
      }

      trigger.style.height = `${(((maxTravel - y) / maxTravel)*100).toFixed(2)}%`;

      onHeld({y: (y / maxTravel).toFixed(2)});
    }

    const release = () => {
      if (activePointerId !== null) lockedPointers.delete(activePointerId);
      activePointerId = null;
      trigger.style.transition = 'height 0.12s ease-out';
      trigger.style.height = '100%';
      onHeld({ y: 0 });
    };
    releasers.push(release);

    triggerEl.addEventListener('pointerdown', (e) => {
      if (activePointerId !== null) {
        if (triggerEl.hasPointerCapture(activePointerId)) return;
        release();
      }
      lockedPointers.add(e.pointerId);
      activePointerId = e.pointerId;
      triggerEl.setPointerCapture(e.pointerId);
      trigger.style.transition = 'none';
      updateHeight(e.clientY);
    });

    triggerEl.addEventListener('pointermove', (e) => {
      if (e.pointerId !== activePointerId) return;
      updateHeight(e.clientY);
    });

    const reset = (e) => {
      if (e.pointerId !== activePointerId) return;
      release();
    };

    triggerEl.addEventListener('pointerup', reset);
    triggerEl.addEventListener('pointercancel', reset);
    triggerEl.addEventListener('lostpointercapture', reset);
}

document.querySelectorAll('.trigger-holder').forEach(tr => {
    const code = tr.dataset.tr;

    setupTrigger(tr, ({y}) => {
        send(`T:${code}:${y}`);
    });
});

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

  const release = () => {
    if (activePointerId !== null) lockedPointers.delete(activePointerId);
    activePointerId = null;
    knob.style.transition = 'transform 0.12s ease-out';
    knob.style.transform = 'translate(0px, 0px)';
    onMove({ x: 0, y: 0 });
  };
  releasers.push(release);

  stickEl.addEventListener('pointerdown', (e) => {
    if (activePointerId !== null) {
      if (stickEl.hasPointerCapture(activePointerId)) return;
      release();
    }
    lockedPointers.add(e.pointerId);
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
    release();
  };

  stickEl.addEventListener('pointerup', reset);
  stickEl.addEventListener('pointercancel', reset);
  stickEl.addEventListener('lostpointercapture', reset);
}

document.querySelectorAll('.joystick').forEach(jst => {
    const code = jst.dataset.jst;

    setupJoystick(jst, ({ x, y }) => {
        send(`J:${code}:${x}:${y}`);
    });
});

document.querySelectorAll('.button').forEach(btn => {
    const code = btn.dataset.btn;
    const holders = new Set();

    const press = (e) => {
        if (!isFreePointer(e.pointerId)) return;
        holders.add(e.pointerId);
        e.preventDefault();
        btn.classList.add('active');

        send(`B:${code}:1`);
    }

    const onEnter = (e) => {
      if (!isFreePointer(e.pointerId) || !activePointers.has(e.pointerId)) return;
      press(e);
    }

    const release = (e) => {
        if (!btn.classList.contains('active') || !holders.has(e.pointerId)) return;
        holders.delete(e.pointerId);
        btn.classList.remove('active');

        send(`B:${code}:0`);
    }

    releasers.push(() => {
      if (!btn.classList.contains('active')) return;
      holders.clear();
      btn.classList.remove('active');
      send(`B:${code}:0`);
    });

    btn.addEventListener('pointerdown', press);
    btn.addEventListener('pointerenter', onEnter);
    btn.addEventListener('pointerleave', release);
    btn.addEventListener('pointerup', release);
    btn.addEventListener('pointercancel', release);
})