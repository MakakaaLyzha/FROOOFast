# Источники, происхождение и лицензии

## Требования

- Пользовательский PDF: `C:\Users\Рицука\Downloads\Гонки лягушек.pdf`, 11 страниц.
- SHA-256: `18af54459c27744f67e4112ba6308136abab235c096951b5c83fb3a967722e6e`.
- Повторно извлечён текст всех 11 страниц 26.11.2026. Визуальный обзор слайдов был выполнен
  в этой переписке. Слайды 5 и 6 используют созданные здесь концепт-изображения кухни и гаража.
- Дополнения пользователя: белый седан, растяжение вверх и возврат формы у вилок,
  Windows x64, правила проверки и две текущие задачи.
- Видео в Telegram (слайд 4) недоступны в переданном PDF; их содержимое не предполагается.

## Технические решения

- https://unity.com/releases/editor/whats-new/6000.3.29f1
  Точная версия, дата выпуска 19.11.2026 и revision 96d2fe17529c.
- https://unity.com/releases/unity-6/support
  Ветка 6.3 LTS поддерживается до декабря 2027.
- https://raw.githubusercontent.com/Unity-Technologies/Graphics/6000.3/staging/Packages/com.unity.render-pipelines.universal/package.json
  URP 17.3.0 рассчитан на Unity 6000.3.
- https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-core/com-unity-render-pipelines-universal
  URP — core package, версия согласуется с Editor.
- https://docs.unity.com/en-us/engine/6000.3/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements
  Требования IL2CPP: Visual Studio с C++ Tools и Windows SDK 10.0.19041.0+.

Ссылки проверены 26.11.2026. Последующие версии не обновляются автоматически.

## Ресурсы текущего проекта

| Ресурс | Происхождение | Ограничения |
|---|---|---|
| Startup.unity и StartupMarker.prefab | Сгенерированы для этого проекта | Технические заготовки, импорт ещё не проверен |
| StartupWhite.mat / StartupGround.mat | Созданы для проекта | Без внешних текстур |
| Куб | Встроенный primitive mesh Unity | Условия Unity |
| URP и модули | Официальные Unity packages | Их пакетные лицензии, после установки сохранить notices |
| C# и PowerShell | Написаны для проекта | Не заявляется лицензия на Unity и сторонние пакеты |

Платные ресурсы не покупались. Музыка, модели Toyota и сторонние изображения в проект
не включались. Для дальнейшего контента вести реестр: файл, автор, URL, лицензия,
необходимость указания автора, изменения. Имя Toyota сейчас служит визуальным референсом;
внешняя лицензированная модель или логотип не приобретались.
