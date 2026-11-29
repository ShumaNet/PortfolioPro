# Mine Horror — Unity Prototype

**A single-player technical prototype of a cave exploration and mining game.**
<img width="1280" height="800" alt="photo_2026-11-29_14-09-26" src="https://github.com/user-attachments/assets/dd2735ac-4bf4-4b32-8e96-0b3d25b4037a" />
<img width="784" height="1168" alt="photo_2026-11-29_14-10-07" src="https://github.com/user-attachments/assets/555399a4-b77d-4ebf-ac22-0855c80f7dbe" />
<img width="1277" height="832" alt="photo_2026-11-29_14-09-28" src="https://github.com/user-attachments/assets/4facbf00-a3f6-4b72-8a0a-f0482c6939bc" />

[Gameplay Video / Demo] · [Screenshots]

## English

### Overview

Mine Horror is a technical prototype of a cave exploration game built with Unity.

The project explores a gameplay foundation centered around underground exploration, valuable loot, and rail transportation. The player can travel through a modular cave environment, explore separate locations, collect physical items, and load them into a mine cart.

The prototype focuses on testing core mechanics, procedural environment construction, and the interaction between the player, loot, and the cart.

### Implemented Features

- **Modular cave environment** — tunnel modules with straight and curved sections.
- **Exploration locations** — three separate areas connected by a rail route.
- **Rail cart movement** — the cart can be moved forward and backward along the route.
- **Physical item interaction** — the player can pick up, carry, drop, and load valuable objects.
- **Cargo system** — the cart has 12 cargo slots and displays the total value of accepted items.
- **Item catalog** — items are configured through reusable definitions with unique IDs, prefabs, names, and values.
- **Blender-to-Unity workflow** — editable source models are kept separate from optimized in-game prefabs.

### Technical Highlights

**Environment and route construction**

The cave is assembled from modular sections. Tunnel geometry is adapted to route curves, allowing straight and curved modules to share a consistent construction workflow.

**Loot and cargo interaction**

Loot items use physical objects and interaction logic. The cart detects eligible items placed inside its cargo area, accepts them when space is available, and updates the displayed cargo value.

**Mesh baking**

Static visual geometry is combined by material into baked meshes. Original editable source prefabs are preserved, while gameplay components, colliders, dynamic text, lights, and loot objects remain separate.

In the tested assets, this reduced:
- Rail cart: 79 → 19 GameObjects; 65 → 4 MeshRenderers.
- Straight tunnel module: 221 → 25 GameObjects; 212 → 6 MeshRenderers.

These are object and renderer count reductions, not measured FPS improvements or a claim that the entire scene uses a single draw call.

### Controls

| Action | Keyboard / Gamepad |
| --- | --- |
| Interact / Pick up / Extract cargo | E / Y |
| Drop held item | Q / LB |
| Grab / Release the cart handle | Hold E / Y |

### Technology

- Unity
- C#
- Blender
- Universal Render Pipeline (URP)

### Development Status

This project is an unfinished technical prototype. Development was stopped before the complete gameplay loop was implemented.

**Currently implemented:**
- Cave environment and exploration locations.
- Rail route and mine cart movement.
- Player interaction with physical loot.
- Cargo loading and value display.
- Model baking workflow.

**Not implemented:**
- Complete quota-based gameplay loop.
- Enemies and creature AI.
- Multiplayer and networking.
- Steam integration.
- Save/load system.
- Final level art, lighting, and visual polish.

The prototype is presented as a demonstration of implemented mechanics and technical work, rather than a finished game.

---

## Русский

### О проекте

Mine Horror — технический прототип игры про исследование пещеры и добычу ценностей, разработанный на Unity.

Основная идея проекта строится вокруг исследования подземных локаций, поиска ценного лута и его транспортировки на вагонетке. Игрок может перемещаться по модульному окружению шахты, исследовать отдельные помещения, подбирать физические предметы и загружать их в вагонетку.

В прототипе основное внимание уделено проверке базовых механик, построению окружения и взаимодействию игрока с предметами и транспортом.

### Реализованные возможности

- **Модульное окружение пещеры** — тоннели из прямых и поворотных секций.
- **Исследуемые локации** — три отдельные зоны, соединённые рельсовым маршрутом.
- **Перемещение вагонетки** — движение вперёд и назад по рельсовому пути.
- **Физическое взаимодействие с предметами** — подбор, перенос, выбрасывание и погрузка ценного лута.
- **Система груза** — 12 мест в вагонетке и отображение общей стоимости принятых предметов.
- **Каталог предметов** — настройка предметов через переиспользуемые описания с уникальными ID, префабами, названиями и стоимостью.
- **Процесс Blender → Unity** — редактируемые исходные модели отделены от игровых оптимизированных префабов.

### Технические особенности

**Построение окружения и маршрута**

Пещера собирается из модульных секций. Геометрия тоннелей адаптируется к кривым маршрута, благодаря чему прямые и поворотные модули используют общий подход к построению.

**Взаимодействие с лутом и вагонеткой**

Предметы представлены физическими объектами с системой взаимодействия. Вагонетка обнаруживает подходящие предметы, попавшие внутрь кузова, принимает их при наличии свободного места и обновляет отображаемую стоимость груза.

**Объединение геометрии (Mesh Baking)**

Статическая визуальная геометрия объединяется в меши по материалам. При этом исходные редактируемые префабы сохраняются отдельно, а игровые компоненты, коллайдеры, динамический текст, освещение и предметы остаются самостоятельными объектами.

На проверенных моделях удалось сократить:
- Вагонетка: 79 → 19 GameObject; 65 → 4 MeshRenderer.
- Прямой тоннельный модуль: 221 → 25 GameObject; 212 → 6 MeshRenderer.

Это сокращение количества объектов и рендереров, а не измеренный прирост FPS и не объединение всей сцены в один draw call.

### Управление

| Действие | Клавиатура / Геймпад |
| --- | --- |
| Взаимодействие / Подбор / Извлечение груза | E / Y |
| Выбросить предмет из рук | Q / LB |
| Захватить / Отпустить рукоять вагонетки | Удерживать E / Y |

### Технологии

- Unity
- C#
- Blender
- Universal Render Pipeline (URP)

### Состояние разработки

Проект остался незавершённым техническим прототипом. Разработка была остановлена до реализации полного игрового цикла.

**Реализовано:**
- Окружение пещеры и исследуемые локации.
- Рельсовый маршрут и перемещение вагонетки.
- Взаимодействие игрока с физическими предметами.
- Погрузка груза и отображение его стоимости.
- Процесс объединения моделей.

**Не реализовано:**
- Полный игровой цикл с квотами.
- Противники и искусственный интеллект существ.
- Кооператив и сетевой функционал.
- Интеграция со Steam.
- Система сохранения и загрузки.
- Финальное художественное наполнение уровней, освещение и визуальная полировка.

Проект представлен как демонстрация реализованных механик и технических решений, а не как законченная игра.<img width="1280" height="800" alt="photo_2026-11-29_14-09-58" src="https://github.com/user-attachments/assets/918b0a7b-9877-46d9-9f1a-d2a7bf1b94eb" />
