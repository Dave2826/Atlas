// Muestra solo las etiquetas elegidas y las manda a imprimir
(function () {
    const sheet = document.getElementById('sheet');
    if (!sheet) return;
    const boxes = [...document.querySelectorAll('.cual')];
    const labels = new Map([...sheet.querySelectorAll('.etiqueta-prenda')].map(l => [l.dataset.piece, l]));
    const button = document.getElementById('print');
    const page = document.head.appendChild(document.createElement('style'));

    function render() {
        // Sin casillas para elegir (etiquetas por adelantado) van todas
        let total = boxes.length ? 0 : sheet.querySelectorAll('.etiqueta-prenda').length;
        for (const box of boxes) {
            labels.get(box.dataset.piece).hidden = !box.checked;
            if (box.checked) total++;
        }
        button.disabled = total === 0;
        button.textContent = 'Imprimir ' + total + (total === 1 ? ' etiqueta' : ' etiquetas');

        const roll = document.getElementById('rollo').checked;
        sheet.classList.toggle('rollo', roll);
        page.textContent = roll ? '@page { size: 40mm 40mm; margin: 0; }' : '@page { size: letter; margin: 6mm; }';
    }

    document.addEventListener('change', render);
    document.querySelectorAll('[data-todas]').forEach(all => all.addEventListener('click', () => {
        boxes.forEach(box => box.checked = all.dataset.todas === '1');
        render();
    }));
    button.addEventListener('click', () => window.print());
    render();
})();
