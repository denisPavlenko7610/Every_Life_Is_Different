# «Завтрашний эфир» — сценарий острова (пролог, главы 1–3)

Версия 2 · 24.12.2026 · SUR-01, правка «усилить тайну» · **сценарий, не реализация**. Спойлеры. Основа — [SURVIVAL_STORY](../../SURVIVAL_STORY.md), правила режима — [SURVIVAL_MODE](../../SURVIVAL_MODE.md).

## Как читать

- Каждая строка таблиц с ID — одна строка игры. RU и EN — исходники для перевода на 13 языков (SUR-25). ID не менять.
- `{hero}` — имя героя, `{time}` — игровое время. Род героя неизвестен: в русских строках о нём нет слов с родом, это правило держать и в переводах.
- Кто: `Герой`, `Рут`, `Тео`, `Ирис`, `Голос`, `Выбор` (вариант ответа), `Цель` (HUD), `Находка` (журнал), `Экран` (подпись).
- «Факт» — то, что записывает мир после сцены. Доверие меняют обычные правила отношений; «+» и «−» — направление, числа задаёт SUR-27.
- Ирис называет только имя. Фамилию Вельт группа узнаёт в главе 7.
- Голос не представляется. Имя Ады на острове не звучит.
- Загадку никто не объясняет вслух. Спутники говорят, что видят и чувствуют; вывод делает игрок.

## Ход дней

Дни даны для быстрого прохождения. Сцены ждут своих условий, а не даты; лишний день не наказывает.

| День | Что происходит | Эфир в 20:00 |
|---|---|---|
| 1 | авария, вода, костёр, навес, SOS | нет, приёмник ещё сохнет |
| 2 | обломки, приборы | `isl.air.1` |
| 3 | дождь в названный час | `isl.air.2` |
| 4 | отмель, маяк, ночь в башне | `isl.air.3` |
| 5 | возвращение, разговор с Рут | `isl.air.4` |
| 6 | пустое гнездо | `isl.air.5` |
| 7 | грот, камертон, архив, огонь на материке | `isl.air.6` |
| 8–9 | плот, Тео | `isl.air.7` |
| 10 | сборы; отплытие на рассвете 11-го | `isl.air.8` |

## Пролог «Рейс 17»

### P1 · Место у окна

**Место:** салон гидросамолёта. **Начало:** новая игра. **Участники:** Герой, Ирис, Рут за открытой дверью кабины; Тео спит, трое пассажиров сидят впереди спиной. **Учит:** выбирать ответ.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.p1.01 | Экран | Рейс 17. До побережья сорок минут. | Flight 17. Forty minutes to the coast. |
| isl.p1.02 | Рут | Говорит пилот. Небо чистое, море спокойное. Скучный полёт — хороший полёт. | This is your pilot. Clear sky, calm sea. A boring flight is a good flight. |
| isl.p1.03 | Выбор | Спросить пилота про маршрут | Ask the pilot about the route |
| isl.p1.04 | Выбор | Спросить соседку про чемоданчик | Ask your neighbour about her case |
| isl.p1.05 | Рут | Вдоль островов. Самый дальний без имени, на карте только номер. Там никто не живёт. | Along the islands. The farthest has no name, just a number on the chart. Nobody lives there. |
| isl.p1.06 | Ирис | Это приёмник. Старый, семейный. Я собираю звуки, которые больше никто не слушает. | It's a receiver. An old one, from my family. I collect sounds nobody listens to any more. |
| isl.p1.07 | Ирис | А ты куда летишь? | And where are you headed? |
| isl.p1.08 | Герой | В Willowbrook. Там начинается новая жизнь. | To Willowbrook. A new life starts there. |

**Факт:** `isl.fact.met_ruth` или `isl.fact.met_iris` (доверие +).

### P2 · Стрелки

**Место:** там же. **Начало:** сразу после P1. **Участники:** те же.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.p2.01 | Рут | Странно. Все стрелки встали. Все сразу. | That's odd. The needles just stopped. All of them at once. |
| isl.p2.02 | Тео | Что значит — все? | What do you mean, all of them? |
| isl.p2.03 | Рут | Значит, сажусь на глаз. Пристегнитесь. Сейчас же! | It means I'm landing by eye. Belts on. Now! |

Свет моргает, гул нарастает, удар о воду, темнота. Крови и крупных планов нет.
**Факт:** `isl.fact.crash`.

## Глава 1 «Берег»

### 1.1 · Живы

**Место:** пляж, утро. **Начало:** `crash`. **Участники:** Герой, Рут. **Учит:** идти, говорить.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1a.01 | Цель | Найти выживших | Find the survivors |
| isl.1a.02 | Рут | {hero}! Ты как? Руки, ноги на месте? | {hero}! Are you all right? Arms, legs, all there? |
| isl.1a.03 | Рут | Нас было семеро. Трое успели на второй плот, его унесло течением. Плот крепкий. Они справятся. | There were seven of us. Three made it to the second raft, and the current took it. It's a sturdy raft. They'll manage. |
| isl.1a.04 | Герой | А остальные? | And the others? |
| isl.1a.05 | Рут | Двое где-то здесь. Я пойду вдоль воды, ты — к обломкам. | Two are somewhere here. I'll follow the shoreline, you take the wreck. |

**Факт:** `isl.fact.found_ruth`.

### 1.2 · Плотник

**Место:** обломки на мелководье. **Начало:** `found_ruth`. **Участники:** Герой, Тео. **Учит:** действие вдвоём — сдвинуть балку.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1b.01 | Тео | Эй! Дверь заклинило. Подними балку, я толкну изнутри. | Hey! The door's jammed. Lift that beam, I'll push from inside. |
| isl.1b.02 | Тео | Спасибо. Тео. Строю дома. Самолёты, видимо, не стоит. | Thanks. I'm Theo. I build houses. Planes, I should leave alone. |
| isl.1b.03 | Тео | Меня в пятницу ждёт дочь. Взрослая, но ждёт. Так что я тут ненадолго. | My daughter's expecting me on Friday. She's grown up, but she's expecting me. So I'm not staying long. |

**Факт:** `isl.fact.found_theo`.

### 1.3 · Чемоданчик

**Место:** роща у пляжа. **Начало:** `found_theo`. **Участники:** Герой, Ирис.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1c.01 | Ирис | Я цела. И он цел, только промок. | I'm fine. So is this. Just wet. |
| isl.1c.02 | Герой | Все вещи утонули, а приёмник спасён? | Everything sank, and you saved the radio? |
| isl.1c.03 | Ирис | Понимаю, как это выглядит. Дай ему сутки у огня. Вдруг пригодится. | I know how it looks. Give it a day by the fire. It might be useful. |
| isl.1c.04 | Цель | Набрать воды и развести костёр | Collect water and light a fire |
| isl.1c.05 | Цель | Построить навес до темноты | Build a shelter before dark |

**Факт:** `isl.fact.found_iris`. Дальше игрок сам собирает лагерь; спутники помогают.

### 1.4 · Одно сообщение

**Место:** рация из кабины, лагерь, закат дня 1. **Начало:** есть огонь и навес. **Участники:** все четверо.
**Важно:** выбранная строка SOS запоминается. В 3.4 она прозвучит с плёнки слово в слово.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1d.01 | Рут | Аварийная рация жива. Батареи хватит на одно сообщение. Говори ты, у меня голос дрожит. | The emergency radio works. There's battery for one message. You speak. My voice is shaking. |
| isl.1d.02 | Выбор | Рейс 17. Нас четверо на острове. Все живы. Ждём помощи. | Flight 17. Four of us on an island. All alive. Waiting for help. |
| isl.1d.03 | Выбор | Рейс 17. Трое на плоту, ищите их первыми. Мы справимся. | Flight 17. Three on a raft, look for them first. We can hold on. |
| isl.1d.04 | Выбор | Это рейс 17. Если кто-то слышит — просто ответьте. | This is Flight 17. If anyone can hear this, just answer. |
| isl.1d.05 | Экран | Тишина. | Silence. |
| isl.1d.06 | Рут | Ушло. Кто-нибудь услышит. Должны услышать. | It went out. Somebody will hear it. Somebody has to. |

**Факт:** `isl.fact.sos_sent` с ID выбранной строки. Варианты: все — Рут +; «трое на плоту» — ещё Ирис +.

### 1.5 · Первая ночь

**Место:** костёр. **Начало:** `sos_sent`. **Участники:** все. **Учит:** роли в лагере.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1e.01 | Тео | Кому-то надо следить за огнём. | Somebody has to watch the fire. |
| isl.1e.02 | Выбор | Подежурю. Спите. | I'll take the watch. Get some sleep. |
| isl.1e.03 | Выбор | Давайте по очереди. | Let's take turns. |
| isl.1e.04 | Тео | Ладно. Разбудишь, если что. | All right. Wake me if anything happens. |
| isl.1e.05 | Ирис | По очереди — честно. Я первая, всё равно не усну. | Turns are fair. I'll go first. I won't sleep anyway. |

**Факт:** `isl.fact.first_night`. Дежурство героя: Тео +, утром меньше энергии. Очередь: Ирис +, без потери энергии.

### 1.6 · Приборы

**Место:** кабина самолёта, день 2. **Начало:** `first_night`. **Участники:** Герой, Рут.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1f.01 | Цель | Осмотреть кабину самолёта | Search the cockpit |
| isl.1f.02 | Рут | Посмотри на часы. И на компас. И на высотомер. | Look at the clock. And the compass. And the altimeter. |
| isl.1f.03 | Герой | Они встали в одну секунду. | They stopped in the same second. |
| isl.1f.04 | Рут | Так не ломается. Одно — да. Всё сразу — нет. | Things don't break like that. One of them, sure. Not all at once. |
| isl.clue.stopped_dials.title | Находка | Остановленные приборы | Stopped instruments |
| isl.clue.stopped_dials.text | Находка | Часы, компас и высотомер замерли одновременно, хотя питаются по-разному. Следов огня и обрыва нет. Самолёт не сломался. Его как будто заставили замолчать. | The clock, compass and altimeter froze together, though each works differently. No burns, no broken wires. The plane didn't fail. It's as if something told it to be quiet. |

**Факт:** улика `clue.stopped_dials`.

### 1.7 · Метеосводка на завтра

**Место:** костёр, 20:00 дня 2. **Начало:** приёмник пролежал сутки у огня, `clue.stopped_dials`. **Участники:** все.
**Постановка:** музыки нет, только огонь и шум эфира. Сначала 01, затем `isl.air.1` целиком, без реплик поверх. После «Конец сводки» — три секунды тишины. Шутка Тео звучит первой, и никто не смеётся. Ирис узнала голос и не говорит об этом; игра это не подчёркивает.
**Карта:** чёрные камни видны только из лагеря, с моря их закрывает мыс (учесть в SUR-21).

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1g.01 | Экран | Шипение. Потом чей-то вдох, совсем близко. | Static. Then someone draws a breath, very close. |
| isl.1g.02 | Тео | Прогноз погоды. Мы упали с неба, а нам читают прогноз. | A weather report. We fall out of the sky and get a weather report. |
| isl.1g.03 | Рут | Станция, ответьте! Говорит рейс 17! Станция! | Station, come in! This is Flight 17! Station! |
| isl.1g.04 | Экран | Никто не отвечает. Частота пуста, будто там никого и не было. | No one answers. The frequency is empty, as if nobody had ever been there. |
| isl.1g.05 | Тео | Чёрные камни. Их видно только отсюда, где мы сидим. | The black rocks. You can only see them from here. From where we're sitting. |
| isl.1g.06 | Герой | Ирис, ты побледнела. | Iris, you've gone pale. |
| isl.1g.07 | Ирис | Замёрзла. Просто замёрзла. | I'm cold. Just cold. |
| isl.1g.08 | Выбор | Перенесём вещи выше. Сейчас же. | Let's move our things higher. Right now. |
| isl.1g.09 | Выбор | Проверим её. Отметим черту на песке. | Let's test her. Mark a line in the sand. |
| isl.1g.10 | Цель | Дождаться завтрашней погоды | Wait for tomorrow's weather |

**Факт:** `isl.fact.first_broadcast`. Перенос: Ирис +. Черта: Тео +, утром волна останавливается ровно у чёрных камней, за чертой; ценные вещи не теряются никогда.

### 1.8 · Ровно в срок

**Место:** лагерь, день 3, час из прогноза. **Начало:** пошёл дождь. **Участники:** кто рядом.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.1h.01 | Тео | Ну вот. Минута в минуту. | Well. Right on the minute. |
| isl.1h.02 | Рут | Я двадцать лет слушаю синоптиков. Так точно не бывает. | I've listened to forecasters for twenty years. Nobody is that exact. |
| isl.clue.first_forecast.title | Находка | Точный прогноз | An exact forecast |
| isl.clue.first_forecast.text | Находка | Женский голос назвал час дождя и место, куда дойдёт волна. Всё совпало. Откуда она это знает, не объяснила, себя не назвала. Сказала только: «Метеосводка на завтра». | A woman's voice named the hour of the rain and how far the waves would reach. Both were right. She didn't say how she knew, and gave no name. Only: "Weather report for tomorrow." |

**Факт:** улика `clue.first_forecast`. **Глава 1 закрыта.**

## Глава 2 «Голос»

### 2.1 · Огонёк на скале

**Место:** костёр, вечер дня 3, после `isl.air.2`. **Участники:** все. **Учит:** собирать отряд.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2a.01 | Рут | Маяк на скале. Я думала, туда не добраться. | The lighthouse on the rock. I thought we couldn't reach it. |
| isl.2a.02 | Ирис | Возьми меня. Если там станция, я в ней разберусь. | Take me. If there's a station up there, I can make sense of it. |
| isl.2a.03 | Тео | Меня возьми. Если там дверь, я её открою. | Take me. If there's a door up there, I'll open it. |
| isl.2a.04 | Цель | Пройти по отмели к маяку | Cross the sandbar to the lighthouse |

**Факт:** `isl.fact.lighthouse_known`. Отряд — до двух спутников, можно идти с любым составом. Реплики следующих сцен говорит тот, кто пришёл; если никого из названных нет, строка пропускается. Обязательный смысл всегда есть в находках.

### 2.2 · Дверь

**Место:** подножие маяка, отлив. **Начало:** герой дошёл. **Препятствие:** засов заржавел, рядом лежит лом.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2b.01 | Экран | На двери: «Станция 1. Прибой». | On the door: "Station 1. Surf." |
| isl.2b.02 | Тео | Лет пятьдесят не открывали. Петли хорошие. Делал человек с руками. | Nobody's opened this in fifty years. Good hinges, though. Whoever made them knew the work. |
| isl.2b.03 | Рут | Тогда кто читает нам погоду? | Then who's reading us the weather? |

**Факт:** `isl.fact.station_open`.

### 2.3 · Свет

**Место:** машинная комната. **Начало:** `station_open`. **Загадка 1, питание:** ручной генератор, три рубильника, подсказка — выцветшая схема на стене рядом. Свет нужно зажечь до 20:00; если опоздали, эфир ждёт следующего вечера.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2c.01 | Цель | Запустить генератор маяка | Start the lighthouse generator |
| isl.2c.02 | Ирис | Схема на стене. Кто-то рисовал для тех, кто придёт потом. | There's a diagram on the wall. Someone drew it for whoever came after. |
| isl.2c.03 | Тео | Лампа — раз. Насос — два. А третий куда? | One's the lamp. Two's the pump. So where does the third one go? |
| isl.2c.04 | Экран | Маяк горит. | The lighthouse is lit. |

**Факт:** `isl.fact.lighthouse_lit`. Прилив закрыл отмель; в башне две койки, вода и консервы, можно ночевать.

### 2.4 · Мёртвый передатчик

**Место:** радиорубка, 20:00. **Начало:** `lighthouse_lit`. **Участники:** отряд. Из приёмника на столе звучит `isl.air.3`; передатчик рядом холодный.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2d.01 | Ирис | Она говорит с этой частоты. С этой комнаты. А тут пыль в палец толщиной. | She's on this frequency. She's in this room. And the dust is a finger thick. |
| isl.2d.02 | Рут | Маяк мы зажгли час назад. Откуда она знает? | We lit that lamp an hour ago. How does she know? |
| isl.2d.03 | Герой | Батареи высохли. Он не может работать. | The batteries are bone dry. It can't be working. |
| isl.clue.dead_transmitter.title | Находка | Мёртвый передатчик | Dead transmitter |
| isl.clue.dead_transmitter.text | Находка | Батареи сухие, кабель отсоединён, пыль не тронута. На корпусе дата: пятьдесят лет назад. Но голос идёт именно на этой частоте и сильнее всего слышен здесь. | Dry batteries, a disconnected cable, unbroken dust. The date on the case is fifty years old. Yet the voice uses this very frequency, and it's loudest here. |

**Факт:** улика `clue.dead_transmitter`.

### 2.5 · В пустой микрофон

**Место:** там же, сразу после.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2e.01 | Экран | Микрофон ни к чему не подключён. | The microphone isn't connected to anything. |
| isl.2e.02 | Выбор | Кто вы? | Who are you? |
| isl.2e.03 | Выбор | Спасибо за погоду. | Thank you for the weather. |
| isl.2e.04 | Выбор | Промолчать | Say nothing |
| isl.2e.05 | Экран | Только шум. Похоже на прибой, но море с другой стороны. | Only static. It sounds like surf, but the sea is on the other side. |

**Факт:** `isl.fact.mic_choice` с выбором. На острове ответа нет; строка может вернуться в главе 12, это решает SUR-29.

### 2.6 · Двадцать лет без аварий

**Место:** лагерь, день 5. **Начало:** отряд вернулся. **Участники:** Герой, Рут.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2f.01 | Рут | Двадцать лет без единой аварии. А теперь три человека неизвестно где. | Twenty years without an accident. And now three people are who knows where. |
| isl.2f.02 | Выбор | Мы живы, потому что за штурвалом была ты. | We're alive because you were flying. |
| isl.2f.03 | Выбор | Что случилось там, в кабине? | What happened up there in the cockpit? |
| isl.2f.04 | Выбор | Давай найдём их. Потом будем винить. | Let's find them first. Blame can wait. |
| isl.2f.05 | Рут | Может быть. Скажешь мне это ещё раз, когда нас будет семеро. | Maybe. Tell me that again when there are seven of us. |
| isl.2f.06 | Рут | Кое-что я слышала перед самым ударом. Пока не могу об этом. Решишь, что я сошла с ума. | I heard something, right before we hit. I can't talk about it yet. You'd think I'd lost my mind. |
| isl.2f.07 | Рут | Вот это разговор. Дай мне час, и я за работу. | Now you're talking. Give me an hour and I'm back to work. |

Ответы по порядку: 02 → 05, 03 → 06, 04 → 07. **Факт:** `isl.fact.ruth_talk`. Все варианты Рут +; 03 ещё `isl.fact.ruth_hint`.

### 2.7 · Она о нас

**Место:** костёр у южного берега, 20:00 дня 5. **Начало:** `clue.dead_transmitter`, `ruth_talk`, костёр горит. Если не горит, цель просит развести огонь.
**Постановка:** обычный тёплый вечер, группа ест и почти не слушает. Звучит `isl.air.4`; на слове «костёр» разговоры обрываются. Ответа сцена не даёт, версий никто не предлагает.
**Карта:** с моря костёр закрыт скалами (учесть в SUR-21).

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.2g.01 | Цель | Развести костёр и послушать эфир | Light the fire and listen to the broadcast |
| isl.2g.02 | Тео | Это она про нас. | She's talking about us. |
| isl.2g.03 | Рут | На море ни огонька. На скале никого. Откуда нас видно? | Not a light on the sea. Nobody on the rock. Where could anyone see us from? |
| isl.2g.04 | Герой | «Снова». Она сказала «снова». | "Again." She said "again." |
| isl.2g.05 | Экран | Ирис записывает каждое слово. Рука у неё дрожит. | Iris is writing down every word. Her hand is shaking. |
| isl.2g.06 | Тео | Я сегодня спать не буду. | I'm not sleeping tonight. |
| isl.clue.campfire_line.title | Находка | Слова о костре | Words about the fire |
| isl.clue.campfire_line.text | Находка | «У южного берега снова горит костёр. Хорошо, что вы его не погасили». Мы обошли весь берег: чужих следов нет, море пустое, с воды огонь закрывают скалы. Увидеть его можно, только сидя рядом с нами. | "The fire is burning on the south shore again. It's good you didn't let it go out." We searched the whole shore. No strange footprints, an empty sea, and rocks hide the fire from the water. The only way to see it is to be sitting next to us. |

**Факт:** улика `clue.campfire_line`. **Глава 2 закрыта.**

## Глава 3 «Плот»

### 3.1 · Пустое гнездо

**Место:** зал станции под радиорубкой, день 6. **Начало:** третий рубильник из 2.3 теперь открывает люк. **Участники:** отряд.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3a.01 | Цель | Узнать, почему нам не отвечают | Find out why nobody answers |
| isl.3a.02 | Ирис | Станция расстроена. Как пианино, из которого вынули струну. | The station's out of tune. Like a piano with a string missing. |
| isl.3a.03 | Герой | Здесь что-то стояло. Размером с руку. | Something used to stand here. About as long as an arm. |
| isl.clue.empty_cradle.title | Находка | Пустое гнездо | Empty cradle |
| isl.clue.empty_cradle.text | Находка | В центре пульта — гнездо для большого камертона. Болты откручены аккуратно, инструмент положен на место. Это не поломка и не кража в спешке. Кто-то снял его нарочно и знал, что делает. | In the middle of the console is a cradle for a large tuning fork. The bolts were removed neatly, the tool put back in its place. Not damage, not a hurried theft. Someone took it out on purpose and knew exactly how. |
| isl.note.wet_steps | Находка | На полу старые потёки. Кто-то носил отсюда вниз, к гроту, что-то тяжёлое и возвращался мокрым. | Old water stains on the floor. Someone carried something heavy down to the grotto and came back wet. |

**Факт:** улика `clue.empty_cradle`, цель «грот». Вечером `isl.air.5`.

### 3.2 · Грот

**Место:** грот под маяком, большой отлив дня 7. **Загадка 2, вода и поплавок:** насос из 2.3 и две заслонки опускают воду до ниши; подсказка — метки уровня на стене. Утонуть нельзя: при подъёме воды героя выносит к лестнице.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3b.01 | Цель | Спуститься в грот, пока вода низкая | Go down to the grotto while the water is low |
| isl.3b.02 | Рут | Эти стены не экспедиция строила. Посмотри на кладку. | The expedition didn't build these walls. Look at the stonework. |
| isl.3b.03 | Экран | В нише — свёрток в промасленной ткани. На ткани слова: «Прости. Пусть молчит». | In the niche is a bundle of oiled cloth. Words on the cloth: "Forgive me. Let it stay silent." |
| isl.3b.04 | Герой | Камертон. Его спрятали, но не смогли выбросить. | The tuning fork. They hid it, but couldn't bring themselves to throw it away. |

**Факт:** `isl.fact.fork_1`. Свёрток не называет имени: на Доске версий вопрос «Кто?» остаётся открытым.

### 3.3 · Настройка

**Место:** зал станции. **Начало:** `fork_1`. **Загадка 3, звук:** совместить три тона с тоном камертона; то же видно как три волны на экране. Решается без звука.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3c.01 | Цель | Вернуть камертон и настроить станцию | Return the fork and tune the station |
| isl.3c.02 | Ирис | Не торопи её. Поворачивай, пока волны не лягут одна на другую. | Don't rush it. Turn until the waves lie on top of each other. |
| isl.3c.03 | Экран | Щелчок. Где-то рядом открылся замок. | A click. Somewhere close, a lock opens. |

**Факт:** `isl.fact.station_1_tuned`, открыт архив.

### 3.4 · Плёнка из архива

**Место:** архив станции. **Начало:** `station_1_tuned`. **Участники:** отряд.
**Постановка:** игрок сам ставит плёнку. После 01 звучит строка SOS, выбранная в 1.4 (`isl.1d.02`, `.03` или `.04`), — тем же текстом, тише и с шумом. Дату видно только потом, когда коробку перевернули: до неё у Рут есть разумное объяснение, после — нет. Никто не произносит, что это значит.
Строки Рут и Ирис пропускаются, если их нет в отряде; 04 герой говорит в любом случае.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3d.01 | Экран | Плёнка трогается. Шум. Треск. Потом голос. | The tape starts to turn. Hiss. A crackle. Then a voice. |
| isl.3d.02 | Герой | Это мои слова. С первого вечера. | Those are my words. From the first evening. |
| isl.3d.03 | Рут | Значит, здесь кто-то есть. Нас записали и ушли. Это хорошая новость, слышите? | Then somebody's here. They recorded us and left. That's good news, do you hear me? |
| isl.3d.04 | Герой | Замок был закрыт. На пыли нет ни следа. | The lock was shut. There isn't a mark in the dust. |
| isl.3d.05 | Экран | На обороте коробки: «Принято ночью. Источник не найден». И дата. Пятьдесят лет назад. | On the back of the box: "Received at night. Source not found." And a date. Fifty years ago. |
| isl.3d.06 | Экран | Плёнка кончилась. Никто не выключает магнитофон. | The tape has run out. Nobody switches off the machine. |
| isl.3d.07 | Ирис | Не спрашивайте меня. Пожалуйста. Не сейчас. | Don't ask me. Please. Not now. |
| isl.clue.own_sos.title | Находка | Наш собственный SOS | Our own SOS |
| isl.clue.own_sos.text | Находка | Плёнка из запертого архива. На ней наше сообщение, слово в слово. Рация давно мертва, повторить его мы не могли. Чернила на коробке выцвели, лента пожелтела. Дата — пятьдесят лет назад. | A tape from the locked archive. Our message is on it, word for word. Our radio has been dead for days, so we couldn't have repeated it. The ink on the box has faded, the tape has yellowed. The date is fifty years ago. |
| isl.3d.08 | Выбор | Расскажем остальным всё как есть. | Let's tell the others everything, exactly as it is. |
| isl.3d.09 | Выбор | Пока скажем только, что рация бесполезна. | For now, let's just say the radio is no use. |

**Факт:** улика `clue.own_sos`; `isl.fact.told_truth` или `isl.fact.held_back`. Правда: доверие оставшихся в лагере +. Умолчание: они узнают на следующем эфире, доверие −, запрета нет.

**Доска версий.** Вывод игрок делает сам, соединив `clue.dead_transmitter` и `clue.own_sos`. Только тогда герой произносит его вслух. До этого ни цель, ни спутники, ни подсказки не говорят о времени. Вывод обязателен лишь в главе 5.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.board.time | Герой | Мы зовём на помощь, а слышат нас пятьдесят лет назад. | We're calling for help, and they hear us fifty years ago. |

### 3.5 · Огонь за проливом

**Место:** площадка маяка, вечер дня 7. **Начало:** `clue.own_sos`. **Участники:** отряд.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3e.01 | Рут | Там. На материке. Видишь? Огонь. | There. On the mainland. See it? A fire. |
| isl.3e.02 | Герой | Трое с плота? | The three from the raft? |
| isl.3e.03 | Рут | Должны быть они. Ждать нам больше некого. Значит, поплывём сами. | It has to be them. There's no one left to wait for. So we go ourselves. |
| isl.3e.04 | Цель | Построить плот | Build a raft |

**Факт:** `isl.fact.mainland_fire`. Вечером `isl.air.6`.

### 3.6 · Строим

**Место:** верфь на пляже, дни 8–9. **Плот по частям:** брёвна, настил, опора мачты, парус, руль. После каждой части плот меняется на глазах.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3f.01 | Тео | Сначала брёвна. Потом настил. Парус — последним, иначе уйдёт без нас. | Logs first. Then the deck. The sail goes last, or she'll leave without us. |
| isl.3f.02 | Рут | Курс держать на огонь. Днём — на дым. | Steer for the fire. By day, steer for the smoke. |
| isl.3f.03 | Ирис | Из старых деталей соберём приёмник поменьше. Я без неё не поплыву. | We can build a smaller receiver from the old parts. I'm not leaving without her voice. |

**Факт:** `isl.fact.raft_part_N`; рецепт `craft_receiver`. После второй части вечером `isl.air.7`.

### 3.7 · Подпил

**Место:** верфь, ночь дня 9. **Начало:** готова опора мачты. **Участники:** Герой, Тео.
**Доверие есть:** Тео приходит сам, звучит 01. **Доверия нет:** герой находит подпил при осмотре, звучит 02. Дальше сцена общая.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3g.01 | Тео | Не спишь? Я должен тебе кое-что показать. Только не кричи. | You awake? There's something I have to show you. Just don't shout. |
| isl.3g.02 | Герой | Опора подпилена. Тео, это твоя пила. | The mast step's been sawn. Theo, that's your saw. |
| isl.3g.03 | Тео | Вчера ночью я чуть не уплыл один. Уже отвязал верёвку. | Last night I nearly left on my own. I'd already untied the rope. |
| isl.3g.04 | Тео | И подпилил опору. Чтобы не смог. Чтобы утром пришлось просить вас о помощи. | So I sawed through the step. So that I couldn't. So that in the morning I'd have to ask you for help. |
| isl.3g.05 | Выбор | Главное, что ты здесь. Починим вместе. | You're still here. That's what counts. We'll fix it together. |
| isl.3g.06 | Выбор | Утром расскажешь остальным. Твоими словами. | In the morning you tell the others. In your own words. |
| isl.3g.07 | Тео | Дочка сказала бы так же. | My daughter would have said the same. |
| isl.3g.08 | Тео | Справедливо. Скажу. | That's fair. I will. |

05 → 07, 06 → 08. **Факт:** `isl.fact.theo_confessed`. Оба варианта: опора чинится за один материал, Тео плывёт. 05: Тео +. 06: Тео без изменений, Рут и Ирис +.

### 3.8 · Последний вечер

**Место:** лагерь и маяк, день 10. **Начало:** плот готов, приёмник собран. **Участники:** все.
Перед подтверждением показать список: ключевые вещи в рюкзаках, постройки остаются, вернуться до финала нельзя.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3h.01 | Экран | После отплытия вернуться на остров нельзя. Всё важное для пути уже с вами. | Once you sail, you can't come back to the island. Everything the journey needs is with you. |
| isl.3h.02 | Выбор | Отплываем на рассвете | We sail at dawn |
| isl.3h.03 | Выбор | Ещё не сейчас | Not yet |
| isl.3h.04 | Рут | Маяк гасить? Топлива там на месяц. | Should we put out the light? There's a month of fuel up there. |
| isl.3h.05 | Выбор | Пусть горит. Вдруг кому-то поможет. | Leave it on. It might help somebody. |
| isl.3h.06 | Выбор | Погасим. Сбережём топливо для тех, кто придёт. | Put it out. Save the fuel for whoever comes next. |

После 02 звучит `isl.air.8`. **Факт:** `isl.fact.departure_set`, `isl.fact.light_left_on` или `isl.fact.light_put_out`; оба варианта меняют только вид маяка при отплытии и в эпилоге.

### 3.9 · Рассвет

**Место:** плот, рассвет дня 11. **Начало:** `departure_set`, наступило утро. **Участники:** все четверо.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.3i.01 | Тео | Ну, держись, красавица. Я тебя строил. | Hold together, beautiful. I built you. |
| isl.3i.02 | Ирис | Странно. Мне кажется, мы не уплываем от неё, а плывём к ней. | It's strange. I don't feel we're leaving her behind. I feel we're sailing towards her. |
| isl.3i.03 | Герой | Кто-то зажёг тот огонь. Узнаем, кто. | Somebody lit that fire. Let's find out who. |
| isl.3i.04 | Экран | Конец первой части. Остров «Прибой». | End of part one. Surf Island. |

**Факт:** `isl.fact.departed`. **Глава 3 закрыта, конец среза.**

## Эфир

Порядок сводки: начало → погода → деталь → конец. Детали звучат по одному разу, когда выполнено условие. В лишние вечера — только погода. Погода и часы берутся из расписания, поэтому верны всегда. Приливы, волна и течение из деталей закреплены игрой до эфира.

| ID | Кто | RU | EN |
|---|---|---|---|
| isl.air.open | Голос | Метеосводка на завтра. | Weather report for tomorrow. |
| isl.air.clear | Голос | День ясный, ветер слабый. | A clear day, light wind. |
| isl.air.rain | Голос | Дождь начнётся в {time}. | Rain will begin at {time}. |
| isl.air.fog | Голос | Утром туман. Рассеется к {time}. | Fog in the morning, clearing by {time}. |
| isl.air.storm | Голос | Гроза придёт в {time}. Укройтесь заранее. | A storm will arrive at {time}. Take shelter early. |
| isl.air.close | Голос | Конец сводки. | End of report. |
| isl.air.1 | Голос | Ночью волна дойдёт до чёрных камней. Поднимите вещи выше. | Tonight the waves will reach the black rocks. Move your things higher. |
| isl.air.2 | Голос | Вода отступит дальше обычного. Отмель к маяку откроется в {time}. | The tide will go out farther than usual. The sandbar to the lighthouse will open at {time}. |
| isl.air.3 | Голос | Маяк на острове снова горит. Его давно не было видно с моря. | The island lighthouse is lit again. It hasn't been seen from the sea for a long time. |
| isl.air.4 | Голос | У южного берега снова горит костёр. Хорошо, что вы его не погасили. | The fire is burning on the south shore again. It's good you didn't let it go out. |
| isl.air.5 | Голос | Под маяком вода опустится ниже последней ступени. Камни будут скользкими. | Beneath the lighthouse the water will drop below the last step. The stones will be slippery. |
| isl.air.6 | Голос | На материке горит огонь. Его жгут люди. | There is a fire on the mainland. People are tending it. |
| isl.air.7 | Голос | Течение повернёт к материку на рассвете. До рассвета на воду не выходите. | The current will turn towards the mainland at dawn. Stay off the water until then. |
| isl.air.8 | Голос | Завтра на этом берегу будет тихо. Дальше слушайте на той же частоте. | Tomorrow this shore will be quiet. Keep listening on the same frequency. |

| Деталь | Условие | Почему это честно |
|---|---|---|
| 1 | приёмник высох | волну ставит игра на эту ночь; дождь дня 3 закреплён |
| 2 | `clue.first_forecast` | большой отлив закреплён и повторяется каждый день до входа в маяк |
| 3 | `lighthouse_lit` | уже случилось |
| 4 | костёр горит в 20:00 | уже случилось |
| 5 | `clue.empty_cradle` | низкая вода закреплена и повторяется до находки камертона |
| 6 | `mainland_fire` | уже случилось; огонь жгут Сэм и Ноа |
| 7 | две части плота | течение задано игрой; плот до утра спустить нельзя |
| 8 | `departure_set` | игрок уже решил и подтвердил |

Для SUR-29: детали 1–8 герой продиктует в финале теми же строками. Поэтому они написаны так, чтобы звучать и как сводка, и как запись из дневника.

## Последствия выборов

Ни один выбор не закрывает главу и не лишает улики.

| Сцена | Влияет на |
|---|---|
| P1 | начальное доверие Рут или Ирис |
| 1.4 | доверие; дословный текст плёнки в 3.4 |
| 1.5 | доверие и энергию утра |
| 1.7 | доверие; вид берега после волны |
| 2.5 | строку, которую можно вернуть в главе 12 |
| 2.6 | доверие Рут; намёк на голос перед падением |
| 3.4 | доверие группы |
| 3.7 | доверие; подпись в эпилоге Тео |
| 3.8, отплытие | время отплытия |
| 3.8, маяк | вид маяка при отплытии и в эпилоге |
