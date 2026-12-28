// Frases como las diria quien captura la ropa que llega. Correr: node --test tests/js/dictation.test.js
const test = require('node:test');
const assert = require('node:assert');
const { readDictation, readProduct, readCodes } = require('../../Atlas/wwwroot/js/dictation.js');

const colors = ['Negro', 'Blanco', 'Azul', 'Azul marino', 'Azul cielo', 'Rojo', 'Rosa', 'Palo de rosa', 'Gris', 'Café'];

const read = text => readDictation(text, colors).items.map(i => `${i.color}: ${i.codes.join(' ')}`);
const problems = text => readDictation(text, colors).problems.join(' ');

test('el color y luego sus etiquetas', () => {
    assert.deepStrictEqual(read('negro 98 110, azul marino 120 al 122'), ['Negro: 98 110', 'Azul marino: 120 121 122']);
    assert.deepStrictEqual(read('rosas etiquetas 5-7'), ['Rosa: 5 6 7']);
});

test('las etiquetas y luego el color', () => {
    assert.deepStrictEqual(read('98 y 110 negras, 9 grises'), ['Negro: 98 110', 'Gris: 9']);
});

test('avisa si falta el color, se repite o no entiende', () => {
    assert.match(problems('98 110'), /color de 98, 110/);
    assert.match(problems('negro 98 98'), /Repetiste el 98/);
    assert.match(problems('turqeza 98'), /turqeza/);
});

test('un solo color ya elegido en pantalla se usa cuando no se dice', () => {
    assert.deepStrictEqual(readDictation('98', colors, 'Rojo').items, [{ color: 'Rojo', codes: [98] }]);
});

test('lo escrito en la casilla: numeros sueltos o corridos', () => {
    assert.deepStrictEqual(readCodes('98, 101 110-112 JOB-000120'), [98, 101, 110, 111, 112, 120]);
    assert.strictEqual(readCodes('98 rojo'), null);
    assert.deepStrictEqual(readCodes(''), []);
});

const catalog = {
    departments: [{ id: '1', name: 'Caballero' }, { id: '2', name: 'Dama' }, { id: '3', name: 'Niños' }, { id: '4', name: 'Niñas' }],
    types: [
        { id: '10', department: '1', name: 'Chamarra de caballero' }, { id: '11', department: '2', name: 'Chamarra de dama' },
        { id: '12', department: '1', name: 'Pantalón de vestir de caballero' }, { id: '13', department: '1', name: 'Camisa casual de caballero' },
        { id: '14', department: '2', name: 'Blusa' }, { id: '15', department: '4', name: 'Vestido de niña' }
    ],
    brands: [{ id: '1', name: 'Sin marca' }, { id: '2', name: 'Nike' }, { id: '3', name: "Levi's" }, { id: '4', name: 'American Eagle' }]
};
const product = text => {
    const p = readProduct(text, catalog);
    return [p.typeId, p.brandId, p.cost];
};

test('prenda, para quien, marca y costo', () => {
    assert.deepStrictEqual(product('chamarra de caballero marca Nike costo 200'), ['10', '2', '200']);
    assert.deepStrictEqual(product('para dama chamarras sin marca, cuestan 150 pesos'), ['11', '1', '150']);
    assert.deepStrictEqual(product('pantalones de vestir para hombre American Eagle'), ['12', '4', null]);
    assert.deepStrictEqual(product('vestidos de niñas'), ['15', null, null]);
    assert.deepStrictEqual(product("blusa Levi's a 90 pesos"), ['14', '3', '90']);
});

test('no adivina si la prenda es de varios y no se dijo para quien', () => {
    const p = readProduct('chamarra nike', catalog);
    assert.strictEqual(p.typeId, null);
    assert.match(p.problems.join(' '), /para quién/);
});

test('lo que sobra son los colores y las etiquetas', () => {
    const p = readProduct('chamarra de caballero Nike costo 200, negras 98 110 y azul marino 120-121', catalog);
    assert.deepStrictEqual(readDictation(p.rest, colors).items.map(i => `${i.color}: ${i.codes.join(' ')}`), ['Negro: 98 110', 'Azul marino: 120 121']);
});
