# Translating Move Controller Extra

Move Controller Extra's window labels (buttons, pop-up messages, the tools menu and the info window) can be shown in any language. Japanese, Korean, Chinese (Simplified and
Traditional) and Russian come with the plugin. They are AI translations, so corrections from native speakers
are welcome.

## Where the files are
```
Plugins\PluginTranslation\MoveController\ja.txt
Plugins\PluginTranslation\MoveController\ko.txt
Plugins\PluginTranslation\MoveController\zh-CN.txt
Plugins\PluginTranslation\MoveController\zh-TW.txt
Plugins\PluginTranslation\MoveController\ru.txt
Plugins\PluginTranslation\MoveController\en.txt    <- English template, written by the plugin
```
The plugin writes `en.txt` at every start (only when its text changed), so it always lists every label of
the installed version.

## Choosing the language
The plugin follows the Windows language. To choose another one, open `UserData\modprefs.ini` and set
`language` in the `[MoveController]` section:
```
[MoveController]
language=ru
```
`auto` = Windows language, `en` = English. The value is the file name without `.txt`.
A second game folder (for example the Unity 6 port, HoneySelect StudioNEOModern) has its own
`UserData\modprefs.ini`.

## Making a translation
1. Start the game once, so `en.txt` is up to date.
2. Copy `en.txt` and name the copy after your language code: `de.txt`, `fr.txt`, `es.txt`, `pt-BR.txt`, ...
3. Each line is `English = translation`. Change only the text **after** the `=` sign.
4. Keep `\n` where a label is split over two lines (the boxes have two short lines).
5. Keep labels short: the boxes are small, and text that is too long is shown smaller. The options (gear) show each
   label on one line; add `\n` to split a long one over two lines (the row grows to fit).
6. Lines starting with `#` are notes. A label you leave out stays in English. Some labels contain ` = `
   themselves (the long info window texts): there too, change only the text after the last ` = ` of the English part.
7. Save as **UTF-8** text. Put your name after `# Translated by:`.
8. Restart the game. The log (`output_log.txt`) says, for example:
   `[MoveController] language "de": 137 of 137 window labels translated (...\de.txt)`

Example:
```
Free\nRotate = Freie\nDrehung
Counter opposite = Gegenseite gegenläufig
```

## Sharing
Give other players your file: they put it in `Plugins\PluginTranslation\MoveController` and restart the
game. You are also welcome to send it to be included in the next release.

## For other modders
The same method is free to use in your own plugins: one folder per plugin under
`Plugins\PluginTranslation\<PluginName>\`, one `English = translation` line per label, `\n` for line breaks,
`#` for notes, UTF-8, and an `en.txt` template written by the plugin. Each plugin then ships, updates and
uninstalls its own translations, and players learn one format for all of them. The code is in
`HSObjMove/Translation.cs` (MIT).
