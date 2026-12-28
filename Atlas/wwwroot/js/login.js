// Entrada animada: si la contraseña falla, el campo la lanza como resortera; si entra, los puntos
// hacen un círculo y sale la palomita. Sin JavaScript (o si algo falla) el formulario se envía normal.
(function () {
    const form = document.getElementById('entrar');
    if (!form || !window.fetch || !form.animate) return;
    const password = document.getElementById('Password');
    const rope = document.getElementById('cuerda');
    const path = rope.querySelector('path');
    const stage = document.getElementById('escena');
    const message = document.getElementById('avisoEntrada');
    const mushroom = document.getElementById('hongo');
    const button = form.querySelector('button[type="submit"]');
    const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const wait = ms => new Promise(done => setTimeout(done, calm ? 0 : ms));

    const bend = depth => path.setAttribute('d', 'M2 4 Q 100 ' + (4 + depth) + ' 198 4');

    // La cuerda se estira y suelta con rebote
    function twang() {
        const start = performance.now();
        const frame = now => {
            const t = (now - start) / 600;
            bend(t >= 1 ? 0 : -18 * Math.exp(-4 * t) * Math.cos(16 * t));
            if (t < 1) requestAnimationFrame(frame);
        };
        requestAnimationFrame(frame);
    }

    // Un punto por caracter (nunca el texto): los mismos que ya se veían en el campo
    function dots(count) {
        const box = password.getBoundingClientRect();
        const origin = stage.getBoundingClientRect();
        return Array.from({ length: Math.min(count, 16) }, (_, i) => {
            const dot = document.createElement('span');
            dot.className = 'punto-vuela';
            dot.style.left = (box.left - origin.left + 16 + i * 14) + 'px';
            dot.style.top = (box.top - origin.top + box.height / 2 - 5) + 'px';
            stage.append(dot);
            return dot;
        });
    }

    async function throwOut(count) {
        if (calm) return;
        const flying = dots(count);
        rope.classList.add('mal');
        bend(16);
        await wait(160);
        twang();
        mushroom.animate([{ rotate: '0deg' }, { rotate: '-14deg' }, { rotate: '12deg' }, { rotate: '-6deg' }, { rotate: '0deg' }], 500);
        await Promise.all(flying.map((dot, i) => dot.animate([
            { transform: 'translate(0, 0)', opacity: 1 },
            { transform: 'translate(' + (i - flying.length / 2) * 14 + 'px, ' + (-150 - (i % 3) * 40) + 'px)', opacity: 1, offset: .55 },
            { transform: 'translate(' + (i - flying.length / 2) * 26 + 'px, 60px)', opacity: 0 }
        ], { duration: 650, easing: 'cubic-bezier(.3,.6,.6,1)', fill: 'forwards' }).finished));
        flying.forEach(dot => dot.remove());
    }

    // Puntos que forman un círculo alrededor del hongo y luego la palomita
    async function welcome() {
        rope.classList.add('bien');
        twang();
        if (calm) return;
        const flying = dots(password.value.length);
        const origin = stage.getBoundingClientRect();
        const center = mushroom.getBoundingClientRect();
        const x = center.left - origin.left + center.width / 2 - 5;
        const y = center.top - origin.top + center.height / 2 - 5;
        await Promise.all(flying.map((dot, i) => {
            const angle = i / flying.length * Math.PI * 2;
            return dot.animate([{}, { left: (x + Math.cos(angle) * 62) + 'px', top: (y + Math.sin(angle) * 62) + 'px' }],
                { duration: 380, delay: i * 14, easing: 'ease-in-out', fill: 'forwards' }).finished;
        }));
        stage.classList.add('dentro');
        mushroom.animate([{ scale: '1' }, { scale: '1.25', translate: '0 -14px' }, { scale: '1' }], { duration: 450 });
        await wait(550);
    }

    form.addEventListener('submit', async event => {
        if (!password.value) return;
        event.preventDefault();
        if (button.disabled) return;
        button.disabled = true;
        message.textContent = '';
        rope.classList.remove('mal', 'bien');

        let response;
        try {
            // "manual": no se sigue el salto, así el recuadro de entrada no se gasta aquí
            response = await fetch(form.action, { method: 'POST', body: new FormData(form), redirect: 'manual' });
        } catch {
            form.submit();
            return;
        }

        if (response.type === 'opaqueredirect') {
            await welcome();
            location.assign(form.dataset.destino);
            return;
        }

        const page = new DOMParser().parseFromString(await response.text(), 'text/html');
        const problem = page.querySelector('.validation-summary-errors');
        if (!response.ok || !problem) {
            form.submit();
            return;
        }

        const length = password.value.length;
        password.value = '';
        await throwOut(length);
        message.textContent = problem.textContent.trim();
        button.disabled = false;
        password.focus();
    });
})();
