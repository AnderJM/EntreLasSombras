# Licencias y origen de los recursos

Inventario de los recursos de terceros o generados que usan las escenas `MainMenu` y `CharacterCreation`. Si añades un recurso nuevo, añádelo aquí con su origen y su licencia.

## Fuentes — SIL Open Font License 1.1

El texto completo de cada licencia está junto a la fuente. La OFL permite usar, modificar y redistribuir las fuentes en el juego, siempre que la licencia las acompañe y no se vendan por separado.

| Fuente | Archivos | Copyright | Licencia |
|---|---|---|---|
| Bebas Neue | `Assets/EntreLasSombras/MainMenu/Fonts/BebasNeue-Regular.ttf`, `BebasNeue SDF.asset` | © 2010 Dharma Type | `MainMenu/Fonts/OFL-BebasNeue.txt` |
| Fira Sans Medium | `Assets/EntreLasSombras/MainMenu/Fonts/FiraSans-Medium.ttf`, `FiraSans-Medium SDF.asset` | © 2012-2015 The Mozilla Foundation and Telefonica S.A. | `MainMenu/Fonts/OFL-FiraSans.txt` |
| Spectral (Regular, Medium) | `Assets/EntreLasSombras/CharacterCreation/Fonts/Spectral-*.ttf`, `Spectral-* SDF.asset` | © 2017 The Spectral Project Authors | `CharacterCreation/Fonts/OFL-Spectral.txt` |
| Liberation Sans (fuente por defecto de TextMesh Pro) | `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` y `Resources/Fonts & Materials/` | © 2010 Google Corporation; © 2012 Red Hat, Inc. | `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt` |

Los `*.ttf` se conservan como fuente original de los atlas SDF de TextMesh Pro, que se generaron a partir de ellos.

## Paquetes de Unity

TextMesh Pro (recursos esenciales en `Assets/TextMesh Pro/`), URP, Input System y uGUI son paquetes de Unity sujetos a la [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) y a los términos del editor de Unity.

## Audio

| Archivo | Uso | Origen |
|---|---|---|
| `MainMenu/Audio/Behind the Window.mp3` | Piano de fondo (menú y creación de personaje) | Generado con **ElevenLabs** (el archivo lleva el manifiesto C2PA de ElevenLabs Inc., tipo *trainedAlgorithmicMedia*). El uso comercial depende del plan de la cuenta que lo generó. **Pendiente: confirmar el plan y anotarlo aquí antes de publicar el juego.** |
| `MainMenu/Audio/UI_Navegar_Suave.wav`, `UI_Confirmar_Suave.wav`, `UI_Volumen_Suave.wav` | Sonidos de interfaz | Sonidos propios del proyecto. Los archivos no incluyen metadatos de origen. **Pendiente: confirmar su procedencia.** |

## Imágenes

| Archivos | Origen |
|---|---|
| `CharacterCreation/Art/Recibidor.png` | Imagen de referencia aportada por el equipo («Fondo limpio del recibidor»), generada con un modelo de imagen de **OpenAI** (lleva un manifiesto C2PA de OpenAI). Se usa sin modificar. |
| `MainMenu/Art/*.png` (fondo, capas de luz, cortinas, figura, lluvia, gotas, máscara del cristal, `TitleGrunge`, `BrushStroke`) | Capas recortadas y procesadas por script a partir de la ilustración de referencia del equipo «Ventana lluviosa, habitación en sombras». La lluvia, las gotas y las texturas son procedurales. |
| `CharacterCreation/Art/Retrato_Chico.png`, `Retrato_Chica.png` | Recortes procesados de las ilustraciones de referencia del equipo («Estudiante universitario de mirada cansada», «Estudiante universitaria entre sombras»). |
| `CharacterCreation/Art/Marco.png`, `Panel.png`, `LineaFade.png` | Generados de forma procedural para el proyecto. |

**Pendiente:** confirmar con quien aportó las ilustraciones de referencia con qué herramienta se generaron y bajo qué condiciones, y anotarlo aquí.

## Modelo 3D

| Archivo | Origen |
|---|---|
| `ArtSource/Characters/Chico/protagonista_base.blend` | Malla base generada con **Tripo AI** (objeto `tripo_…`) y metarig de Rigify (Blender, GPL; los rigs creados con Rigify no quedan sujetos a la GPL). El uso comercial de la malla depende del plan de Tripo de la cuenta que la generó. **Pendiente: confirmarlo.** |
