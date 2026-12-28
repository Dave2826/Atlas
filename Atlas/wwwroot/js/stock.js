// Captura de piezas: por cada color elegido se escriben los numeros de las etiquetas puestas.
// La talla la dice cada etiqueta (impresa por adelantado).
(function () {
    const form = document.getElementById('addForm');
    const blocks = document.getElementById('blocks');
    const picker = document.getElementById('colorPicker');
    const button = document.getElementById('addButton');
    const type = document.getElementById('ProductTypeId');
    const labels = JSON.parse(blocks.dataset.labels || '{}');
    const typed = new Map(); // color -> lo escrito, para no perderlo al cambiar la seleccion

    const node = (tag, className, text) => {
        const item = document.createElement(tag);
        if (className) item.className = className;
        if (text !== undefined) item.textContent = text;
        return item;
    };

    const allowed = () => ((type ? type.selectedOptions[0]?.dataset.sizes : blocks.dataset.sizes) || '').split('|').filter(Boolean);

    function render() {
        const colors = [...form.querySelectorAll('[data-color]:checked')];
        blocks.replaceChildren(...colors.map((box, i) => {
            const color = box.dataset.color;
            const card = node('fieldset', 'tarjeta bloque');
            const title = node('legend', 'titulo-bloque');
            const dot = node('span', 'circulo chico');
            dot.style.setProperty('--color', box.dataset.swatch);
            title.append(dot, node('span', '', color), node('small', 'total'));
            const hidden = node('input');
            Object.assign(hidden, { type: 'hidden', name: 'lines[' + i + '].Color', value: color });
            const codes = node('input', 'form-control');
            Object.assign(codes, { name: 'lines[' + i + '].Codes', inputMode: 'tel', autocomplete: 'off', placeholder: 'Ej. 98, 101, 110-112', value: typed.get(color) ?? '' });
            codes.setAttribute('aria-label', 'Etiquetas en ' + color);
            codes.dataset.codes = color;
            card.append(title, hidden, codes, node('p', 'resumen mb-0 mt-2'), node('p', 'aviso mb-0 text-danger'));
            return card;
        }));
        document.getElementById('blocksEmpty').hidden = colors.length > 0;
        count();
    }

    // Dice de que talla es cada numero escrito y avisa lo que no se va a poder guardar
    function count() {
        const seen = new Set();
        const sizesAllowed = allowed();
        let total = 0;
        blocks.querySelectorAll('.bloque').forEach(card => {
            const codes = readCodes(card.querySelector('[data-codes]').value);
            const bySize = new Map();
            const problems = codes ? [] : ['Escribe solo números, por ejemplo 98, 101, 110-112.'];
            for (const code of codes ?? []) {
                const size = labels[code];
                if (seen.has(code)) problems.push('El ' + code + ' está repetido.');
                else if (!size) problems.push('El ' + code + ' no está impreso o ya se usó.');
                else if (sizesAllowed.length && !sizesAllowed.includes(size)) problems.push('El ' + code + ' es talla ' + size + ' y esta prenda no la maneja.');
                else bySize.set(size, (bySize.get(size) ?? 0) + 1);
                seen.add(code);
            }
            const sum = codes?.length ?? 0;
            card.querySelector('.total').textContent = sum + (sum === 1 ? ' pieza' : ' piezas');
            card.querySelector('.resumen').textContent = [...bySize].map(([size, n]) => size + ': ' + n).join(', ');
            card.querySelector('.aviso').textContent = problems.join(' ');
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

    function choose(select, value) {
        if (!select || !value || select.value === value) return;
        select.value = value;
        select.dispatchEvent(new Event('change'));
    }

    // Del texto saca prenda, marca y costo; regresa lo que sobra (colores y etiquetas)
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
        const marked = boxes.filter(b => b.checked);
        const read = readDictation(text, boxes.map(b => b.dataset.color), marked.length === 1 ? marked[0].dataset.color : null);
        for (const item of read.items) {
            boxes.find(b => b.dataset.color === item.color).checked = true;
            typed.set(item.color, item.codes.join(', '));
            said.push(item.color + ': ' + item.codes.join(', '));
        }
        problems.push(...read.problems);
        render();

        const understood = document.getElementById('entendido');
        understood.textContent = 'Entendí: ' + said.join('; ') + '. Revisa abajo y guarda.';
        understood.hidden = said.length === 0;
        const missed = document.getElementById('noEntendido');
        missed.textContent = problems.join(' ') || (said.length ? '' : 'Di el color y los números de las etiquetas.');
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
        if (event.target.matches('[data-color]')) render();
    });
    form.addEventListener('input', event => {
        if (!event.target.dataset.codes) return;
        typed.set(event.target.dataset.codes, event.target.value);
        count();
    });
    // Enter (o un lector de codigo de barras) no envia: separa el siguiente numero
    form.addEventListener('keydown', event => {
        if (event.key !== 'Enter' || !event.target.dataset.codes) return;
        event.preventDefault();
        if (event.target.value.trim()) event.target.value = event.target.value.trim().replace(/,$/, '') + ', ';
        event.target.dispatchEvent(new Event('input', { bubbles: true }));
    });

    // Si el servidor regreso el alta por un error, no se pierde lo capturado
    const captured = JSON.parse(form.dataset.captured || '{}');
    for (const [key, color] of Object.entries(captured).filter(([k]) => k.endsWith('.Color'))) {
        const box = [...picker.querySelectorAll('[data-color]')].find(b => plain(b.dataset.color) === plain(color));
        if (box) box.checked = true;
        typed.set(box?.dataset.color ?? color, captured[key.slice(0, -'Color'.length) + 'Codes'] ?? '');
    }

    // Al cambiar de prenda cambian las tallas que se aceptan
    type?.addEventListener('change', count);
    document.getElementById('departamento')?.addEventListener('change', count);
    render();
})();
