// Captura de piezas: por cada color elegido sale un bloque con un contador por talla elegida
(function () {
    const form = document.getElementById('addForm');
    const blocks = document.getElementById('blocks');
    const picker = document.getElementById('colorPicker');
    const button = document.getElementById('addButton');
    const amounts = new Map(); // "color|talla" -> cantidad, para no perderla al cambiar la seleccion

    const node = (tag, className, text) => {
        const item = document.createElement(tag);
        if (className) item.className = className;
        if (text !== undefined) item.textContent = text;
        return item;
    };

    function counter(color, size, name) {
        const row = node('div', 'talla');
        row.append(node('span', '', size));
        const step = node('span', 'paso');
        const input = node('input', 'form-control');
        Object.assign(input, { type: 'number', min: 0, inputMode: 'numeric', placeholder: '0', name, value: amounts.get(color + '|' + size) ?? '' });
        input.setAttribute('aria-label', 'Piezas ' + color + ' talla ' + size);
        input.dataset.key = color + '|' + size;
        for (const [delta, text, label] of [[-1, '\u2212', 'Quitar'], [1, '+', 'Agregar']]) {
            const control = node('button', delta > 0 ? 'mas' : '', text);
            control.type = 'button';
            control.dataset.paso = delta;
            control.setAttribute('aria-label', label + ' una pieza ' + color + ' talla ' + size);
            step.append(control);
        }
        step.insertBefore(input, step.lastChild);
        row.append(step);
        return row;
    }

    function render() {
        const sizes = [...form.querySelectorAll('[data-size]:checked')].map(box => box.dataset.size);
        const colors = [...form.querySelectorAll('[data-color]:checked')];
        blocks.replaceChildren();

        if (sizes.length) colors.forEach((box, i) => {
            const color = box.dataset.color;
            const card = node('fieldset', 'tarjeta bloque');
            const title = node('legend', 'titulo-bloque');
            const dot = node('span', 'circulo chico');
            dot.style.setProperty('--color', box.dataset.swatch);
            title.append(dot, node('span', '', color), node('small', 'total'));
            const hidden = node('input');
            Object.assign(hidden, { type: 'hidden', name: 'lines[' + i + '].Color', value: color });
            card.append(title, hidden, ...sizes.map(size => counter(color, size, 'lines[' + i + '].Amounts[' + size + ']')));
            blocks.append(card);
        });

        document.getElementById('blocksEmpty').hidden = blocks.childElementCount > 0;
        count();
    }

    function count() {
        let total = 0;
        blocks.querySelectorAll('.bloque').forEach(card => {
            const sum = [...card.querySelectorAll('input[type="number"]')].reduce((a, i) => a + (Number(i.value) || 0), 0);
            card.querySelector('.total').textContent = sum + (sum === 1 ? ' pieza' : ' piezas');
            total += sum;
        });
        button.disabled = total === 0;
        button.textContent = total > 0 ? 'Agregar ' + total + (total === 1 ? ' pieza' : ' piezas') : 'Agregar piezas';
    }

    function addColor() {
        const input = document.getElementById('otherColor');
        const name = formatText(input.value, 'frase');
        if (!name) return;
        let box = [...picker.querySelectorAll('[data-color]')].find(b => plain(b.dataset.color) === plain(name));
        if (!box) {
            const wrap = node('div');
            box = node('input', 'btn-check');
            Object.assign(box, { type: 'checkbox', id: 'otro' + picker.childElementCount });
            box.dataset.color = name;
            box.dataset.swatch = '#ffffff';
            const label = node('label', 'color');
            label.htmlFor = box.id;
            label.append(node('span', 'circulo'), name);
            wrap.append(box, label);
            picker.append(wrap);
        }
        box.checked = true;
        input.value = '';
        render();
    }

    // Lo escrito o dictado llena los contadores; nada se guarda hasta tocar "Agregar"
    function fill() {
        const boxes = [...form.querySelectorAll('[data-color]')];
        const sizeBoxes = [...form.querySelectorAll('[data-size]')];
        const marked = boxes.filter(b => b.checked);
        const { items, problems } = readDictation(document.getElementById('dictado').value,
            sizeBoxes.map(b => b.dataset.size), boxes.map(b => b.dataset.color),
            marked.length === 1 ? marked[0].dataset.color : null);
        for (const item of items) {
            boxes.find(b => b.dataset.color === item.color).checked = true;
            sizeBoxes.find(b => b.dataset.size === item.size).checked = true;
            amounts.set(item.color + '|' + item.size, String(item.qty));
        }
        render();

        const understood = document.getElementById('entendido');
        understood.textContent = 'Entendí: ' + items.map(i => i.qty + ' ' + i.size + ' ' + i.color).join(', ') + '. Revisa abajo y toca Agregar.';
        understood.hidden = items.length === 0;
        const missed = document.getElementById('noEntendido');
        missed.textContent = problems.join(' ') || (items.length ? '' : 'Di cuántas, de qué talla y de qué color.');
        missed.hidden = !missed.textContent;
    }

    document.getElementById('leerDictado').addEventListener('click', fill);
    document.getElementById('dictado').addEventListener('keydown', event => {
        if (event.key === 'Enter') { event.preventDefault(); fill(); }
    });
    document.getElementById('addColor').addEventListener('click', addColor);
    document.getElementById('otherColor').addEventListener('keydown', event => {
        if (event.key === 'Enter') { event.preventDefault(); addColor(); }
    });
    form.addEventListener('change', event => {
        if (event.target.matches('[data-size], [data-color]')) render();
    });
    form.addEventListener('input', event => {
        if (!event.target.dataset.key) return;
        amounts.set(event.target.dataset.key, event.target.value);
        count();
    });
    // Enter en una cantidad no debe enviar a medias
    form.addEventListener('keydown', event => {
        if (event.key === 'Enter' && event.target.dataset.key) event.preventDefault();
    });

    render();
})();
