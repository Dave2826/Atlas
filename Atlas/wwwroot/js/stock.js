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

        const empty = document.getElementById('blocksEmpty');
        if (type) empty.textContent = type.value === '0' ? 'Elige la prenda y toca un color.'
            : sizes.length ? 'Toca un color.' : 'Esta prenda no tiene tallas definidas: las capturas al guardar.';
        empty.hidden = blocks.childElementCount > 0;
        count();
    }

    function count() {
        let total = 0;
        blocks.querySelectorAll('.bloque').forEach(card => {
            const sum = [...card.querySelectorAll('input[type="number"]')].reduce((a, i) => a + (Number(i.value) || 0), 0);
            card.querySelector('.total').textContent = sum + (sum === 1 ? ' pieza' : ' piezas');
            total += sum;
        });
        const pieces = total + (total === 1 ? ' pieza' : ' piezas');
        // En el alta se puede guardar sin piezas; al resurtir no
        if ('alta' in button.dataset) button.textContent = total > 0 ? 'Guardar producto y ' + pieces : 'Guardar producto';
        else {
            button.disabled = total === 0;
            button.textContent = total > 0 ? 'Agregar ' + pieces : 'Agregar piezas';
        }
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

    // En el alta las tallas salen de la prenda elegida
    const type = document.getElementById('ProductTypeId');
    function sizesOfType() {
        const list = (type.selectedOptions[0]?.dataset.sizes || '').split('|').filter(Boolean);
        document.getElementById('tallas').replaceChildren(...list.map(size => {
            const box = node('input');
            Object.assign(box, { type: 'checkbox', checked: true });
            box.dataset.size = size;
            return box;
        }));
        render();
    }

    function choose(select, value) {
        if (!select || !value || select.value === value) return;
        select.value = value;
        select.dispatchEvent(new Event('change'));
    }

    // Del texto saca prenda, marca y costo; regresa lo que sobra (colores y cantidades)
    function fillProduct(text, said, problems) {
        const department = document.getElementById('departamento');
        const brand = document.getElementById('BrandId');
        const listed = select => [...select.options].filter(o => o.value !== '0')
            .map(o => ({ id: o.value, name: o.text, department: o.dataset.group }));
        const found = readProduct(text, { departments: listed(department), types: listed(type), brands: listed(brand) });
        choose(department, found.departmentId);
        choose(type, found.typeId);
        choose(brand, found.brandId);
        const cost = document.getElementById('Cost');
        if (cost && found.cost) {
            cost.value = found.cost;
            cost.dispatchEvent(new Event('input', { bubbles: true }));
        }
        for (const [select, id] of [[type, found.typeId], [brand, found.brandId]])
            if (id) said.push(select.selectedOptions[0].text);
        if (cost && found.cost) said.push('costo ' + found.cost);
        problems.push(...found.problems);
        return found.rest;
    }

    // Lo escrito o dictado llena el formulario; nada se guarda hasta tocar el boton
    function fill() {
        const said = [];
        const problems = [];
        let text = document.getElementById('dictado').value;
        if (type) text = fillProduct(text, said, problems);

        const boxes = [...form.querySelectorAll('[data-color]')];
        const sizeBoxes = [...form.querySelectorAll('[data-size]')];
        const marked = boxes.filter(b => b.checked);
        const read = readDictation(text, sizeBoxes.map(b => b.dataset.size), boxes.map(b => b.dataset.color),
            marked.length === 1 ? marked[0].dataset.color : null);
        if (sizeBoxes.length) {
            for (const item of read.items) {
                boxes.find(b => b.dataset.color === item.color).checked = true;
                sizeBoxes.find(b => b.dataset.size === item.size).checked = true;
                amounts.set(item.color + '|' + item.size, String(item.qty));
                said.push(item.qty + ' ' + item.size + ' ' + item.color);
            }
            problems.push(...read.problems);
        } else if (read.items.length || read.problems.length) problems.push('Falta saber la prenda para las tallas.');
        render();

        const understood = document.getElementById('entendido');
        understood.textContent = 'Entendí: ' + said.join(', ') + '. Revisa abajo y guarda.';
        understood.hidden = said.length === 0;
        const missed = document.getElementById('noEntendido');
        missed.textContent = problems.join(' ') || (said.length ? '' : 'Di cuántas, de qué talla y de qué color.');
        missed.hidden = !missed.textContent;
    }

    document.getElementById('leerDictado')?.addEventListener('click', fill);
    document.getElementById('dictado')?.addEventListener('keydown', event => {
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

    // Si el servidor regreso el alta por un error, no se pierde lo capturado
    const captured = Object.entries(JSON.parse(form.dataset.captured || '{}'));
    for (const [key, color] of captured.filter(([k]) => k.endsWith('.Color'))) {
        const prefix = key.slice(0, -'Color'.length) + 'Amounts[';
        const box = [...picker.querySelectorAll('[data-color]')].find(b => plain(b.dataset.color) === plain(color));
        if (box) box.checked = true;
        for (const [k, value] of captured) if (k.startsWith(prefix)) amounts.set(color + '|' + k.slice(prefix.length, -1), value);
    }

    if (type) {
        type.addEventListener('change', sizesOfType);
        document.getElementById('departamento').addEventListener('change', sizesOfType);
        sizesOfType();
    } else render();
})();
