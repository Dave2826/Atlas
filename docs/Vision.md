# Atlas — Visión del Proyecto

## Atlas y sus sistemas

Atlas es la plataforma que agrupa varios sistemas, cada uno como aplicación aparte. El primero es el de
Joben's Moda; este documento describe ese sistema. Lo que varios compartan se separará cuando un segundo
sistema lo necesite.

## Misión

Proveer a Joben's Moda de un sistema de gestión retail moderno, confiable y sencillo de usar, que automatice las tareas repetitivas del día a día, centralice la información del negocio y permita tomar decisiones informadas sin requerir conocimientos técnicos especializados.

## Objetivos

- **Centralizar la operación**: Unificar inventario, ventas, apartados, vales, clientes y caja en un solo sistema.
- **Eliminar hojas de cálculo**: Reemplazar los procesos manuales (Excel, libretas) por flujos digitales con validación y trazabilidad.
- **Reducir errores operativos**: Automatizar cálculos de inventario, totales de venta y control de apartados.
- **Agilizar la atención al cliente**: Permitir consultas rápidas de precios, disponibilidad e historial del cliente.
- **Proveer visibilidad del negocio**: Generar reportes e indicadores clave sin intervención manual.
- **Ser intuitivo**: Diseñar la interfaz para usuarios con poca experiencia en computadoras.

## Filosofía

Atlas no es un ERP genérico. Es un sistema hecho a la medida de una tienda de ropa real, con sus procesos, sus retos y su forma de trabajar. Cada funcionalidad responde a una necesidad concreta identificada en la operación diaria de Joben's Moda.

El sistema se construye de forma incremental: primero lo que duele, después lo que mejora, al final lo que optimiza.

## Principios

- Los datos pertenecen al negocio, no al sistema.
- Una interfaz simple es mejor que una interfaz bonita.
- El sistema se adapta al usuario, no al revés.
- Lo que no está documentado no existe.
- Las decisiones arquitectónicas se registran y se justifican.

## Alcance inicial

El sistema abarca los siguientes módulos funcionales:

- **Catálogos**: Productos, Departamentos, Tipos de Producto, Marcas, Tallas.
- **Inventario**: Control de existencias por producto y talla.
- **Ventas**: Registro de ventas con cálculo automático de totales y descuentos.
- **Apartados**: Gestión de apartados con pagos parciales y seguimiento de vencimientos.
- **Vales**: Emisión y redención de vales de compra.
- **Clientes**: Registro e historial de clientes.
- **Pedidos**: Prendas que el cliente encarga y lista para surtir.
- **Caja**: Apertura, cierre y control de sesiones de caja.
- **Gastos**: Registro de gastos operativos.
- **Reportes**: Consultas de ventas, inventario, clientes y actividad.

Lo que ya está construido y lo que falta se ve en el [roadmap](Roadmap.md).

Quedan fuera del alcance inicial la facturación electrónica, la integración con bancos, el e-commerce y la operación multi-tienda. Estos módulos se evaluarán en fases posteriores.
