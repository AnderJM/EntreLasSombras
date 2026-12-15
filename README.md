# Entre las Sombras

Proyecto de Unity del juego *Entre las Sombras*. Hoy incluye el **menú principal** (habitación con tormenta, lluvia en el cristal, piano de fondo y menú de opciones) y la pantalla de **creación de personaje** (elegir Chico o Chica y ponerle nombre).

## Requisitos

- **Unity 6000.6.12f1** (`m_EditorVersionWithRevision: 6000.6.12f1 (ab2f669eaf9f)`, según `ProjectSettings/ProjectVersion.txt`). Instálala desde Unity Hub → *Installs* → *Install Editor* (o desde el archivo de versiones de Unity). Con otra versión, Unity pedirá actualizar el proyecto: no lo hagas en tu rama sin hablarlo con el equipo.
- **Git** (2.30 o superior).
- **Blender 5.3** solo si vas a editar el personaje (ver más abajo).

El proyecto usa URP, el Input System y TextMesh Pro. Los paquetes se descargan solos desde el registro de Unity la primera vez que se abre (`Packages/manifest.json`).

> **Git LFS no hace falta.** Ningún archivo pasa de 9 MB y el repositorio entero ocupa unos 40 MB, así que todo se descarga con un `git clone` normal.

## Clonar el repositorio

```bash
git clone https://github.com/AnderJM/EntreLasSombras.git
cd EntreLasSombras
```

La primera vez que lo abras, Unity tardará unos minutos en generar `Library/`. Es normal; esa carpeta no se sube al repositorio.

## Abrirlo en Unity Hub

1. Abre **Unity Hub** → pestaña **Projects**.
2. Pulsa **Add** → **Add project from disk** (o la flecha junto a *Open* → *Add project from disk*).
3. Elige la carpeta `EntreLasSombras` que acabas de clonar (la que contiene `Assets/`, `Packages/` y `ProjectSettings/`).
4. Comprueba que en la columna *Editor version* aparece **6000.6.12f1** y haz clic en el proyecto para abrirlo.

## Probar el juego

1. En la ventana **Project**, abre `Assets/Scenes/MainMenu.unity` (doble clic).
2. Pulsa **Play** (▶) en la parte superior del editor.

Es importante empezar siempre desde `MainMenu`: el piano y los sonidos de interfaz viven en el objeto `MenuAudio` de esa escena y continúan en la siguiente pantalla.

### Qué se puede probar hoy

**Nueva partida → elegir personaje → elegir nombre → confirmar**

1. **Menú principal:** suena el piano, llueve y caen relámpagos. Se navega con ratón o teclado (flechas + Enter). *Opciones* permite reducir destellos y ajustar volúmenes; *Continuar* aparece desactivado porque aún no hay partidas guardadas.
2. **Nueva partida:** fundido a la pantalla de creación. El piano sigue sonando sin cortarse.
3. **Elegir personaje:** selecciona la tarjeta del Chico o la de la Chica y pulsa *Continuar*. *Volver* regresa al menú principal.
4. **Elegir nombre:** escribe un nombre (máx. 16 caracteres) o usa el predeterminado (Mateo / Lucía).
5. **Confirmar:** aparece el mensaje *«Personaje confirmado: <nombre>. La pantalla de capítulos aún no está conectada.»* y la consola muestra un aviso.

> **ChapterSelect todavía está pendiente.** Al confirmar, `CharacterCreationController` intenta cargar la escena `ChapterSelect`, que aún no existe. Por eso el recorrido termina en la confirmación. Cuando se cree esa escena hay que añadirla a *File → Build Settings*; podrá leer la elección desde `NewGameSession.Character` y `NewGameSession.PlayerName`.

## Dónde editar cada pantalla

| Pantalla | Escena | Scripts | Arte, fuentes y audio |
|---|---|---|---|
| Menú principal | `Assets/Scenes/MainMenu.unity` (objetos `Stage`, `MenuCanvas`, `MenuAudio`) | `Assets/EntreLasSombras/MainMenu/Scripts/` — `MainMenuController.cs` (botones y opciones), `StormController.cs` (lluvia y relámpagos), `GlassDroplets.cs`, `Breathing.cs`, `MeshSway.cs`, `StageFitter.cs`, `SelectOnHover.cs` | `MainMenu/Art/`, `MainMenu/Fonts/`, `MainMenu/Materials/`, `MainMenu/Shaders/` |
| Opciones (dentro del menú) | `MainMenu.unity` | `MainMenuController.cs` (panel) y `MenuSettings.cs` (valores guardados en PlayerPrefs) | — |
| Audio del menú (piano y sonidos de interfaz) | Objeto `MenuAudio` en ambas escenas | `MainMenu/Scripts/MenuAudio.cs` | `Assets/EntreLasSombras/MainMenu/Audio/` |
| Creación de personaje (selección y nombre) | `Assets/Scenes/CharacterCreation.unity` (`CreationCanvas` → `SeleccionPanel`, `NombrePanel`) | `Assets/EntreLasSombras/CharacterCreation/Scripts/` — `CharacterCreationController.cs` (flujo), `CharacterCard.cs` (tarjetas), `FocusFx.cs` (resaltado), `NewGameSession.cs` (datos elegidos y nombres predeterminados) | `CharacterCreation/Art/`, `CharacterCreation/Fonts/`, `CharacterCreation/Materials/` |
| Capítulos | *Pendiente* (`ChapterSelect`) | Se conecta desde el campo *Chapter Scene Name* de `CharacterCreationController` | — |

Los nombres de escena que cargan los botones se cambian desde el Inspector: *Character Scene Name* en `MainMenuController` y *Chapter Scene Name* / *Main Menu Scene* en `CharacterCreationController`.

## Personaje en Blender (archivo editable en progreso)

**`ArtSource/Characters/Chico/protagonista_base.blend`** es el **archivo editable de Blender, todavía en progreso**, del protagonista (Chico).

- Contiene la malla base y el esqueleto `metarig` (Rigify, 159 huesos) colocado sobre ella.
- **El rig está a medias:** el metarig aún no se ha generado como rig de control y la malla todavía no está enlazada al esqueleto (sin grupos de vértices ni modificador Armature). No está listo para exportar a Unity.
- No depende de texturas externas: se abre tal cual con **Blender 5.3**.
- Está fuera de `Assets/` a propósito, para que Unity no lo importe.

## Trabajar en equipo: ramas y pull requests

No trabajes directamente sobre `main`. Para cada tarea:

```bash
git switch main
git pull
git switch -c tu-nombre/descripcion-corta     # p. ej. ana/pantalla-capitulos
```

Mientras trabajas:

- **Cierra la escena que no estés editando** y evita que dos personas toquen la misma escena a la vez: los `.unity` son difíciles de fusionar. Avisa al equipo si vas a editar `MainMenu.unity` o `CharacterCreation.unity`.
- **Sube siempre el `.meta`** de cada archivo nuevo, movido o renombrado dentro de `Assets/`. Sin él, las referencias se rompen en el equipo de los demás. Mueve y renombra los archivos desde la ventana *Project* de Unity, no desde el explorador.
- Revisa qué vas a subir antes de cada commit con `git status`. Nunca subas `Library/`, `Temp/`, `Logs/` ni `UserSettings/` (el `.gitignore` ya las excluye).

Para guardar y compartir:

```bash
git add -A
git status                       # revisa la lista
git commit -m "Pantalla de capítulos: primera versión"
git push -u origin tu-nombre/descripcion-corta
```

Después, en GitHub, pulsa **Compare & pull request** (o *Pull requests → New pull request*), elige `main` como destino y describe qué cambia y cómo probarlo. Otra persona del equipo lo revisa antes de fusionarlo. Con la CLI de GitHub: `gh pr create --base main --fill`.

## Estructura del repositorio

```
Assets/
  Scenes/                    MainMenu.unity, CharacterCreation.unity
  EntreLasSombras/
    MainMenu/                Art, Audio, Fonts, Materials, Scripts, Shaders
    CharacterCreation/       Art, Fonts, Materials, Scripts
  Settings/                  Assets de URP (PC y móvil)
  TextMesh Pro/              Recursos de TMP (se cargan por código desde Resources/)
  InputSystem_Actions.inputactions
ArtSource/Characters/Chico/  protagonista_base.blend (Blender, en progreso)
Packages/                    manifest.json, packages-lock.json
ProjectSettings/
LICENCIAS-RECURSOS.md        Origen y licencia de fuentes, audio e imágenes
```

## Licencias de los recursos

Consulta [`LICENCIAS-RECURSOS.md`](LICENCIAS-RECURSOS.md). Las fuentes son SIL Open Font License 1.1 y su texto de licencia va junto a cada una.
