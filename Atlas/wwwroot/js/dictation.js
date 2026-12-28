// Entiende frases como "2 medianas azul cielo, 1 grande azul marino" para llenar las cantidades.
// Todo pasa en el navegador y no guarda nada: la persona revisa y toca "Agregar".
(function (root) {
    const plain = text => text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();
    // "negras", "negro" y "negra" quedan igual; se aplica a lo dicho y a la lista de colores
    const stem = word => word.replace(/([aeiou][ls])es$/, '$1').replace(/s$/, '').replace(/a$/, 'o');

    const NUMBERS = ['cero', 'uno', 'dos', 'tres', 'cuatro', 'cinco', 'seis', 'siete', 'ocho', 'nueve', 'diez',
        'once', 'doce', 'trece', 'catorce', 'quince', 'dieciseis', 'diecisiete', 'dieciocho', 'diecinueve', 'veinte'];
    const WORDS = Object.fromEntries(NUMBERS.map((word, i) => [word, i]));
    Object.assign(WORDS, { un: 1, una: 1, treinta: 30, cuarenta: 40 });

    // De la frase mas larga a la mas corta, para que "doble extra grande" no se lea como "grande"
    const SIZES = [
        ['triple extra grande', 'XXXG'], ['doble extra grande', 'XXG'], ['extra extra grande', 'XXG'],
        ['extra grande', 'XG'], ['extra chica', 'XCH'], ['unitalla', 'Unitalla'], ['mediana', 'M'], ['mediano', 'M'],
        ['grande', 'G'], ['chica', 'CH'], ['chico', 'CH'], ['xxxg', 'XXXG'], ['xxg', 'XXG'], ['xch', 'XCH'],
        ['xg', 'XG'], ['ch', 'CH'], ['m', 'M'], ['g', 'G']
    ].map(([phrase, size]) => [phrase.split(' ').map(stem), size]);

    // Palabras que se dicen y no cambian nada
    const FILLERS = new Set(['y', 'de', 'del', 'en', 'color', 'talla', 'tallas', 'numero', 'pieza', 'piezas', 'con',
        'la', 'el', 'las', 'los', 'son', 'hay', 'llegaron', 'llego', 'tambien', 'mas', 'otra', 'otro', 'otras', 'otros', 'luego']);

    const matches = (words, at, phrase) => phrase.every((part, i) => words[at + i] !== undefined && stem(words[at + i]) === part);

    function tokens(text, sizes, colors) {
        const words = plain(text)
            .replace(/(\d+)\s*(?:a|-)?\s*(\d+)\s*mes(?:es)?/g, ' meses$1_$2 ')
            .replace(/treinta y (\w+)/g, (all, unit) => WORDS[unit] < 10 ? String(30 + WORDS[unit]) : all)
            .replace(/cuarenta y (\w+)/g, (all, unit) => WORDS[unit] < 10 ? String(40 + WORDS[unit]) : all)
            .split(/[^a-z0-9_]+/).filter(Boolean);
        const known = colors.map(name => [plain(name).split(' ').map(stem), name]).sort((a, b) => b[0].length - a[0].length);
        const found = [];
        let pending = false; // ya se dijo cuantas y falta la talla

        for (let i = 0; i < words.length;) {
            const word = words[i];
            const color = known.find(([phrase]) => matches(words, i, phrase));
            const size = SIZES.find(([phrase]) => matches(words, i, phrase));
            const number = /^\d+$/.test(word) ? Number(word) : WORDS[word];

            if (color) {
                found.push({ type: 'color', value: color[1] });
                i += color[0].length;
            } else if (word.startsWith('meses')) {
                found.push({ type: 'size', value: word.slice(5).replace('_', '-') + ' m' });
                pending = false;
                i++;
            } else if (size) {
                found.push({ type: 'size', value: size[1] });
                pending = false;
                i += size[0].length;
            } else if (number !== undefined) {
                const said = ['talla', 'tallas', 'numero', 'del'].includes(words[i - 1]);
                if (said || (pending && sizes.includes(String(number)))) {
                    found.push({ type: 'size', value: String(number) });
                    pending = false;
                } else {
                    found.push({ type: 'qty', value: number });
                    pending = true;
                }
                i++;
            } else {
                if (!FILLERS.has(word)) found.push({ type: 'unknown', value: word });
                i++;
            }
        }
        return found;
    }

    // Regresa { items: [{ qty, size, color }], problems: [texto] }
    function readDictation(text, sizes, colors, onlyColor) {
        const found = tokens(text, sizes, colors);
        // Si el color se dice antes de la primera talla vale para lo que sigue; si no, para lo de atras
        const first = found.find(t => t.type === 'color' || t.type === 'size');
        const leading = first?.type === 'color';
        const said = [];
        const problems = [];
        let color = null;
        let quantity = null;

        for (const token of found) {
            if (token.type === 'qty') quantity = token.value;
            else if (token.type === 'size') {
                said.push({ qty: quantity ?? 1, size: token.value, color: leading ? color : null });
                quantity = null;
            } else if (token.type === 'color') {
                color = token.value;
                if (!leading) said.filter(item => !item.color).forEach(item => item.color = token.value);
            } else problems.push('No entendí "' + token.value + '".');
        }
        if (quantity !== null) problems.push('Faltó decir la talla de ' + quantity + '.');

        const items = [];
        for (const item of said) {
            item.color ??= onlyColor ?? null;
            if (!sizes.includes(item.size)) problems.push(item.size + ' no es talla de esta prenda.');
            else if (!item.color) problems.push('Faltó el color de ' + item.qty + ' ' + item.size + '.');
            else {
                const same = items.find(i => i.size === item.size && i.color === item.color);
                if (same) same.qty += item.qty;
                else if (item.qty > 0) items.push(item);
            }
        }
        return { items, problems };
    }

    if (typeof module !== 'undefined') module.exports = { readDictation };
    else root.readDictation = readDictation;
})(this);
