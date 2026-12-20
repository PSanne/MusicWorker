# 🎵 MusicWorker

**MusicWorker** ist eine Windows-Anwendung zum Bearbeiten von Musik, geschrieben in C# mit WPF und .NET 10.

MusicWorker vereint **Audio-Editor, Mehrspur-Mischpult und Noten-Editor** in einem Programm – gedacht für
Musikliebhaber ohne Vorkenntnisse. **Version 1.0** umfasst:

- **Editor:** Schneiden, Live-Effekte mit Presets (EQ, Hall, Kompressor, Echo, Chorus, Flanger, Phaser, Tremolo, Noise-Gate, Bandsättigung, Stereo-Breite …), Lautheit in LUFS, Tonhöhen-Werkzeuge mit Autotune, Spektrogramm, Restaurierung (Rauschen, Knackser, Störgeräusche, Übersteuerung, Brummen) sowie De-Esser, natürliche Tonhöhenänderung und **KI-Gesangstrennung**
- **Mischpult:** Spuren mit Fadern, Panorama, Sends, Bussen, Gruppen, Hüllkurven und Auto-Absenkung · Schnitt, Fade-Griffe, Mehrfachauswahl, Kopieren/Einfügen · Takt-Raster mit **Tempospur** · Aufnahme mit Punch-In, Takes/Comping, **geringer Latenz (WASAPI/ASIO) und Mithören** · Mixdown, Einzelspuren und viele Formate (WAV, FLAC, MP3, M4A, OGG)
- **Noten:** Piano-Roll, Instrumente und SoundFonts, MIDI, **Akkorde, Akkordfolgen, Arpeggiator, Schlagzeug-Raster** und ein **Notenblatt** zum Drucken oder als PDF
- **Sicherheit & Hilfe:** automatische Sicherung, Marker, Handbuch (F1) und Update-Hinweis
- **Design (seit 1.1):** *Ansicht → Design* – Hell, Dunkel (dunkles Grau mit heller Schrift) oder wie in Windows eingestellt; wechselt sofort und wird gespeichert
- **Aufnahmen abgleichen (seit 1.3):** mehrere Aufnahmen desselben Stücks (Handy, Rekorder, Mischpult …) automatisch sample-genau übereinanderlegen – auch wenn die Geräte unterschiedlich schnell liefen
- **Gruppen-Equalizer (seit 1.4):** mehrere Spuren gemeinsam mit dem 15-Band-Equalizer entzerren – live während der Wiedergabe
- **Einfügen aus anderen Aufnahmen (seit 1.5):** Ausschnitte über Dateigrenzen hinweg einfügen (Format wird angepasst), *Einfügen und mischen* legt sie wie eine zusätzliche Spur über die Aufnahme, gemeinsame Zwischenablage mit dem Mischpult
- **Instrumente getrennt regeln (seit 1.6):** Schlagzeug, Bass sowie Gitarren & Rest einer fertigen Aufnahme getrennt lauter, leiser oder ganz aus – **ohne KI**; auf Wunsch als drei Spuren ins Mischpult
- **Üben (seit 1.7):** Übungsmodus mit live verändertem Tempo und Tonhöhe, Schleife über ganze Takte, **Akkorderkennung** über der Wellenform und **Taktraster** mit Einrasten
- **Schneiden (seit 1.8):** knackfreie Schnitte (Mikro-Überblendung), **Pausen kürzen** und **an Markern aufteilen** (jedes Stück als eigene Datei)
- **Reparieren (seit 1.9):** **Übersteuerung reparieren** (Declipper), **Brummen entfernen** (50/60 Hz, automatisch erkannt) und der **spektrale Radierer** auf Umschalt+Entf
- **Komfort (seit 1.10):** **Stapelverarbeitung** vieler Dateien (Stille abschneiden, gleich laut, Ein-/Ausblenden, Format), **Titelinformationen mit Cover** beim Export und **Referenz-Vergleich** mit EQ-Vorschlag und A/B-Hören
- **Üben & Verstehen (seit 1.11):** **Tempo-Trainer** (Schleife wird mit jedem Durchlauf schneller), **Songteile erkennen** (Intro, Strophe, Refrain … als Marker), **Melodie in Noten umwandeln** und **Liedtext** groß mitlaufen lassen
- **Klang & Bedienung (seit 1.12):** **Mastering-Assistent**, **Atemgeräusche leiser**, **Vorher/Nachher** (Taste V), **Vorschau-Ausschnitt**, **Verlauf als Liste**, **eigene Tastenkürzel** und **Vorlagen für die Stapelverarbeitung**

## Aufnahmen abgleichen (Version 1.3)

Wer dasselbe Stück mit mehreren Geräten gleichzeitig aufnimmt, bekommt Dateien, die zu unterschiedlichen Zeiten
beginnen. MusicWorker legt sie automatisch genau übereinander:

| Weg | So geht's |
|---|---|
| **Datei → Mehrere Aufnahmen abgleichen …** | Alle Dateien auf einmal auswählen (Strg/Umschalt). Die erste ist die Referenz; MusicWorker legt alle als Spuren ins Mischpult, richtet sie aus und wechselt dorthin. Auch im Menü *Projekt*. |
| **Mischpult: Knopf *Synchronisieren*** | Für Spuren, die schon im Projekt liegen: Clip der Referenzspur anklicken, *Synchronisieren* – alle anderen Spuren werden daran ausgerichtet. |

- **Robust:** funktioniert mit verschiedenen Mikrofonen, Lautstärken, Raumklang, Abtastraten und Kanalzahlen.
- **Genau:** auf ein Sample genau; Aufnahmen, die *früher* begonnen haben, werden ebenfalls richtig eingeordnet.
- **Drift:** Laufen die Geräte minimal unterschiedlich schnell (typisch bei Handys), driften lange Aufnahmen
  auseinander. Das wird gemessen und durch eine winzige Geschwindigkeitsanpassung ausgeglichen.
- **Gemeinsam bearbeiten (seit 1.4):** Die abgeglichenen Aufnahmen landen in der Gruppe „Aufnahmen“. Ein Klick auf
  **Equalizer …** im Gruppen-Kanalzug öffnet den 15-Band-Equalizer mit Voreinstellungen, der auf alle Aufnahmen
  zugleich wirkt – jede Reglerbewegung ist sofort zu hören. Das funktioniert genauso mit jeder selbst angelegten
  Gruppe (*+ Gruppe*, dann im Kanalzug der Spuren die Gruppe wählen).
- **Ehrlich:** Ein Hinweisfenster zeigt für jede Spur Versatz, Sicherheit und Drift. Passt eine Spur nicht
  eindeutig (anderes Stück), bleibt sie liegen. Alles ist mit Strg+Z in einem Schritt rückgängig.

## Stimme & KI (Version 0.15)

Im Editor im neuen Menü **„Stimme & KI“** (wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei, mit Strg+Z rückgängig):

| Bereich | Funktionen |
|---|---|
| **De-Esser** | Scharfe „s“-, „sch“- und „z“-Laute leiser machen, ohne die übrige Stimme zu verändern · Frequenz (3 – 10 kHz), Stärke und Empfindlichkeit einstellbar · funktioniert bei leisen und lauten Aufnahmen gleich |
| **Tonhöhe ändern – Klangfarbe erhalten** | Stimme höher oder tieferstellen, ohne Micky-Maus- oder Monster-Klang · zusätzlich die Klangfarbe allein verändern (heller/jünger oder dunkler/größer) – die Tonhöhe bleibt dabei gleich |
| **Gesang und Begleitung trennen (KI)** | Eine künstliche Intelligenz trennt die Stimme von der Musik: nur den Gesang behalten, nur die Begleitung behalten (Karaoke) oder beides als zwei Spuren ins Mischpult · im Mischpult: Knopf *Gesang trennen (KI)* legt für den gewählten Clip zwei neue Spuren an derselben Stelle an (das Original wird stummgeschaltet) · läuft komplett auf dem eigenen Rechner; das Modell (ca. 35 MB) wird beim ersten Benutzen einmalig heruntergeladen |

## Notenblatt & Aufnahme (Version 0.14)

| Bereich | Funktionen |
|---|---|
| **Notenblatt** | Im Noten-Editor *Notenblatt …*: alle Notenspuren (ohne Schlagzeug) als Noten – mit Titel, Tempoangabe, Taktart, Tonart-Vorzeichen, Violin- oder Bassschlüssel bzw. Klaviersystem bei großem Tonumfang, Notenwerten mit Punktierungen und Haltebögen, Pausen, Balken bei Achteln/Sechzehnteln, Versetzungszeichen und Hilfslinien · Stimmen einzeln oder zusammen, Tonart wählbar (die erkannte Tonart ist vorgewählt) · **Drucken** und **Als PDF speichern** (A4, ohne zusätzlichen PDF-Drucker) |
| **Geringe Latenz** | Im Mischpult unter „Treiber“: *Standard (MME)*, *WASAPI* (geringe Verzögerung), *WASAPI exklusiv* (sehr gering) oder – wenn ein Audio-Interface installiert ist – *ASIO* · Puffer 5 – 80 ms · der Latenzausgleich für Aufnahmen wird automatisch passend gesetzt (bei ASIO meldet der Treiber seine Verzögerung selbst) · klappt ein Treiber nicht, nimmt MusicWorker automatisch den nächst einfacheren und sagt Bescheid |
| **Mithören** | *Mithören* einschalten, Spur scharfschalten: Mikrofon oder Instrument sind über Kopfhörer zu hören – beim Aufnehmen und schon vorher; Lautstärke über den Fader der scharfgeschalteten Spur · bei ASIO zusätzlich Wahl der Eingänge (einzeln oder als Stereo-Paar) und Knopf für die ASIO-Einstellungen |

## Musik-Assistent (Version 0.13)

| Bereich | Funktionen |
|---|---|
| **Tempo und Tonart erkennen** | Editor: *Tonhöhe & Spektrum → Tempo und Tonart erkennen* zeigt BPM und Tonart (z. B. „a-Moll“) der Auswahl oder der ganzen Datei; die Tonart lässt sich für Autotune übernehmen · Mischpult: im Tempo-Menü *Tempo des gewählten Clips erkennen* (wird auf Wunsch Projekttempo, und der Clip wird so verschoben, dass sein erster Schlag auf einem Takt liegt) und *Tonart des gewählten Clips erkennen* |
| **Tempospur** | Tempowechsel ab einem bestimmten Takt (z. B. ein langsamer werdender Schluss): *Tempowechsel → am Abspielkopf einfügen*, bearbeiten oder löschen. Raster, Einrasten, Metronom und alle Notenclips folgen dem Tempoverlauf; im Zeitlineal steht „♩ 90“ an jedem Wechsel · Tempowechsel werden im Projekt und in MIDI-Dateien gespeichert und beim MIDI-Import übernommen |
| **Akkord einfügen** | Im Noten-Editor *Akkord …*: Grundton, Art (Dur, Moll, 7, maj7, m7, vermindert, übermäßig, sus2, sus4), Oktave, Umkehrung und Länge wählen – der Akkord landet am grünen Cursor, danach rückt der Cursor weiter |
| **Akkordfolge** | *Akkordfolge …*: bekannte Folgen (Pop I–V–vi–IV, 50er, Jazz ii–V–I, 12-Takt-Blues, Moll-Pop, Andalusisch …) in jeder Tonart, auf Wunsch mit Septimen und Bass – die Akkorde werden eng geführt, damit sie weich ineinander übergehen. Eine erkannte Tonart wird vorgeschlagen |
| **Arpeggiator** | Akkorde nacheinander spielen: aufwärts, abwärts, auf und ab, Alberti oder zufällig · in 1/8, 1/16, Triolen oder 1/32 · über bis zu 3 Oktaven · Tonlänge von gezupft bis gebunden |
| **Schlagzeug-Raster** | Rhythmus in einem Raster aus Kästchen anklicken (12 Instrumente × 16 Sechzehntel) oder einen fertigen Rhythmus wählen (Rock, Pop, Disco/House, Hip-Hop, Ballade, Funk, Reggae, Shuffle, Bossa Nova, Walzer) und für mehrere Takte einfügen · ein vorhandener Takt wird zum Weiterbearbeiten geladen |

## Restaurierung (Version 0.12)

Alles im neuen Menü **„Reparieren“** des Editors – wirkt auf die Auswahl (ohne Auswahl auf die ganze Datei) und ist mit Strg+Z rückgängig zu machen.

| Bereich | Funktionen |
|---|---|
| **Knackser und Knistern entfernen** | Für digitalisierte Schallplatten und Kassetten oder Klicks von Schnitten: kurze Störungen werden gefunden und aus dem Klang davor und danach neu berechnet · Empfindlichkeit und größte Länge einstellbar · meldet, wie viele Knackser entfernt wurden |
| **Störgeräusch entfernen** | Husten, Klingeln, Stuhlknarren: Stelle markieren → wird durch den Klang davor und danach ersetzt (oder nur leiser gemacht). Im **Spektrogramm mit Strg+Ziehen** lässt sich zusätzlich ein **Frequenzbereich** markieren – dann wird nur z. B. das Klingeln bei 3 kHz entfernt und alles andere bleibt unverändert |
| **Spektraler Radierer** | *Reparieren → Spektraler Radierer* oder **Umschalt+Entf**: wie *Störgeräusch entfernen*, aber ohne Rückfrage – die Markierung (und ein im Spektrogramm markierter Frequenzbereich) wird sofort durch den Klang davor und danach ersetzt |
| **Übersteuerung reparieren** | Für zu laut aufgenommene Dateien: flach abgeschnittene Wellenspitzen werden aus dem Verlauf davor und danach nachgebildet · zeigt vorher, wie viel übersteuert ist · macht das Ergebnis auf Wunsch so weit leiser, dass nichts mehr übersteuert |
| **Brummen entfernen** | Netzbrummen (Erdschleife, Kabel) bei 50 oder 60 Hz samt bis zu 12 Obertönen – die Netzfrequenz wird automatisch erkannt · sehr schmale Kerbfilter, vorwärts und rückwärts angewandt (keine zeitliche Verschiebung) |
| **Rauschen entfernen** | Wie bisher (Rauschprofil lernen, dann entfernen) – jetzt ebenfalls im Menü „Reparieren“ |

## Presets & neue Effekte (Version 0.11)

| Bereich | Funktionen |
|---|---|
| **Klang-Presets** | Oben im Effektbereich: **alle Effekte auf einmal** einstellen – fertig dabei sind „Podcast-Stimme“, „Warme Stimme“, „Radio-Moderation“, „Telefon“, „Großer Saal“, „Lo-Fi / Kassette“, „Gitarre mit Chorus“, „Breites Stereo“ und „Alles aus“. Mit **„Aktuelle Einstellung als Preset speichern …“** wird z. B. „Meine Stimme“ zum eigenen Klang-Preset |
| **Presets je Effekt** | Jeder Effekt hat ein Menü **„Presets ▾“** mit fertigen Einstellungen (z. B. Hall „Kirche“, Kompressor „Sprache / Podcast“, Echo „Ping-Pong“) und eigenen Presets (mit ★). Beim Equalizer heißt es „Eigene ▾“ |
| **Noise-Gate** | Macht Pausen leise – Rauschen und Brummen zwischen den Sätzen verschwinden · Schwelle, Absenkung, Haltezeit, Release |
| **Bandsättigung** | Warme, weiche Verzerrung wie bei einem Tonbandgerät · Drive, Wärme (dämpft Höhen), Anteil |
| **Phaser** | Wandernde Klangfarbe – der „schwebende“ Klang der 70er · Tempo, Tiefe, Rückkopplung, Anteil |
| **Tremolo** | Lautstärke schwankt regelmäßig · Tempo, Tiefe, auf Wunsch als **Stereo-Pendel** |
| **Stereo-Breite** | 0 % = Mono, 100 % = unverändert, bis 200 % = doppelt so breit |

Alle neuen Effekte wirken sofort beim Abspielen, werden mit „Übernehmen“ fest eingerechnet und beim Export auf Wunsch berücksichtigt.
Reihenfolge der Live-Kette: Noise-Gate → Filter → EQ → Bandsättigung → Verzerrung → Kompressor → Chorus → Flanger → Phaser → Tremolo → Stereo-Breite → Echo → Hall.

## Mischpult-Komfort (Version 0.10)

| Bereich | Funktionen |
|---|---|
| **Fade-Griffe** | Jeder Audioclip hat oben links und rechts einen kleinen weißen Griff: nach innen ziehen = **ein- bzw. ausblenden** – die Kurve ist im Clip zu sehen und sofort hörbar |
| **Mehrere Clips** | **Strg+Klick** wählt weitere Clips, **Ziehen in eine freie Fläche** zieht einen Auswahlrahmen, **Strg+A** wählt alle · gewählte Clips lassen sich **gemeinsam verschieben** und löschen |
| **Kopieren & Einfügen** | **Strg+C / Strg+X / Strg+V**: Clips kopieren, ausschneiden und an der Abspielposition einfügen – jeweils auf ihre eigene Spur; mehrmals Strg+V reiht sie hintereinander · **Strg+D** wiederholt die Auswahl direkt dahinter · alles auch per **Rechtsklick auf einen Clip** |
| **Spuren ordnen** | Spurnamen links **nach oben oder unten ziehen** · Rechtsklick auf den Spurnamen: **Farbe** (12 Farben), **Höhe** (klein bis sehr groß), nach oben/unten · Regler **„Spurhöhe“** für alle Spuren |

## Lautheit & Export (Version 0.9)

| Bereich | Funktionen |
|---|---|
| **Lautheit messen** | Menü *Effekte → Lautheit messen*: Gesamtlautheit in **LUFS** (nach ITU-R BS.1770 / EBU R128), Lautheitsumfang (LU), lauteste Stelle und **echte Spitze (dBTP)** – mit Erklärung, was die Werte bedeuten |
| **Auf Lautheit normalisieren** | Knopf **„Lautheit …“**: auf -14 LUFS (Spotify, YouTube, Tidal), -16 (Apple Music, Podcast), -9 (lauter Club-Mix), -23 (Rundfunk) oder einen eigenen Wert. Spitzen über der Obergrenze (Standard -1 dBTP) fängt ein vorausschauender Begrenzer sanft ab |
| **Live-Lautheit** | Während der Wiedergabe zeigt die Statusleiste (Editor) bzw. der Master-Kanalzug (Mischpult) die Lautheit der letzten 3 Sekunden |
| **Exportformate** | **WAV** 16 oder 24 Bit · **FLAC** verlustfrei (16/24 Bit, etwa halb so groß wie WAV) · **MP3** · **M4A/AAC** · **OGG Vorbis** – das zuletzt gewählte Format ist beim nächsten Mal vorausgewählt |
| **Mixdown mit Lautheitsziel** | Beim Mixdown-Export lässt sich gleich das Lautheitsziel wählen (z. B. -14 LUFS) |
| **Einzelspuren (Stems)** | *Projekt → Einzelspuren exportieren*: jede Spur als eigene Datei, alle gleich lang ab Projektbeginn – „wie im Mix“ (mit Fader, Panorama, Effekten und Hall-Anteil; zusammen ergeben sie wieder den Mix) oder „roh“ (nur die Clips) |
| **Ton aus Videos** | MP4, MOV, M4V, WMV, AVI (und MKV, sofern Windows es kennt) öffnen oder ins Mischpult ziehen – die Tonspur wird geladen |

## Sicherheit & Hilfe (Version 0.8)

| Bereich | Funktionen |
|---|---|
| **Automatische Sicherung** | Alle zwei Minuten wird ungespeicherte Arbeit (Editor und Mischpult) in einen eigenen Ordner gesichert. Stürzt MusicWorker ab oder fällt der Strom aus, bietet es beim nächsten Start die **Wiederherstellung** an. Ein-/ausschaltbar im Menü *Datei* |
| **Marker** | Taste **M** (oder Knopf „Marker“) setzt einen Marker an der aktuellen Position – im Editor und im Mischpult, auch während der Wiedergabe · **Bild↑ / Bild↓** springt zum vorherigen / nächsten Marker, „Springen ▾“ listet alle · Fähnchen ziehen = verschieben, Doppelklick = umbenennen (z. B. „Refrain“), Rechtsklick = Menü · Marker wandern beim Schneiden mit, sind rückgängig machbar und werden im Projekt bzw. in **WAV-Dateien** gespeichert (auch andere Audioprogramme lesen sie) |
| **Hilfe-Menü** | **Handbuch als PDF** (F1, liegt dem Programm bei – funktioniert auch ohne Internet) · **Tastenkürzel-Übersicht** · Nach Updates suchen · Über MusicWorker |
| **Update-Hinweis** | Einmal am Tag prüft MusicWorker beim Start, ob es eine neue Version gibt, und zeigt dann oben einen Hinweis mit „Setup herunterladen“. Abschaltbar im Menü *Hilfe* |

## Mischpult (Version 0.3)

Die Registerkarte **„Mischpult“** macht aus MusicWorker eine kleine Mehrspur-Arbeitsumgebung:

| Bereich | Funktionen |
|---|---|
| **Spuren** | Audiodateien als Spuren laden (auch per Drag & Drop, mehrere auf einmal) · Editor-Datei als Spur übernehmen · Clips mit der Maus **verschieben – auch auf andere Spuren** · Positionsgriff, Zoom (Strg+Mausrad), waagerecht scrollen (Umschalt+Mausrad) |
| **Schnitt** | **Teilen** an der Abspielposition (Trenner, Strg+T) · **Verbinden** (Clip mit dem nächsten zusammenführen) · **Auto-Zuschnitt** (Stille am Anfang/Ende entfernen) · **Überblendung** automatisch, sobald sich Clips überlappen (im Clip als ✕ sichtbar) · **Aneinanderreihen / Mixtape** (Clips lückenlos oder mit Überblendung hintereinander) · **Zusammenmischen** (hörbare Spuren in eine neue Spur mischen) · **Rückgängig/Wiederholen** (Strg+Z / Strg+Y, 50 Schritte) |
| **Raster & Loop** | **Takt-Raster** mit Tempo (BPM) und Taktart, Taktnummern · **Einrasten** auf die Schläge · **Loop-Bereich** mit Umschalt+Ziehen oder „Loop = Clip“, Loop ein/aus mit Strg+L |
| **Hüllkurven** | Knopf **„Hüllkurven“**: Lautstärke, Panorama, Hall-/Echo-Send und Hochpass über die Zeit steuern · Klick setzt einen Punkt, Ziehen verschiebt, Doppel- oder Rechtsklick löscht · welche Kurve gezeigt wird, wählst du links in der Spurliste · rastet mit „Einrasten“ auf das Raster ein · „Kurve löschen“ setzt auf den Regler zurück |
| **Auto-Absenkung** | Im Kanalzug unter **„Absenken durch“** eine andere Spur wählen (z. B. Sprache): Diese Spur wird automatisch leiser, solange die gewählte Spur spielt · Regler für Stärke (dB) und Schwelle |
| **Aufnahme** | Knopf **● Aufnahme** (Strg+R) nimmt auf die scharfgeschalteten Spuren auf (● im Spurkopf; ohne scharfe Spur entsteht eine neue) · Audiospuren vom gewählten **Eingang** (mit Pegelanzeige), Notenspuren in **Echtzeit** vom MIDI-Keyboard oder der Computertastatur · **Metronom** und **Vorzähler** (1 Takt) · **Punch-In**: nur im Loop-Bereich neu aufnehmen, mit einem Takt Vorlauf · **Loop-Aufnahme**: mit Loop + Punch-In wird jeder Durchgang ein eigener Take · Latenzausgleich im Menü *Wiedergabe* |
| **Takes & Comping** | Aufnahmen über einen vorhandenen Clip werden zu **Takes** · Doppelklick auf den Clip (oder „Takes …“) öffnet das Comping: über einen Take ziehen = diesen Abschnitt verwenden · **Clear-Comp** (gewählter Take überall) · Take löschen · Anhören · Zusammenfügen |
| **Kanalzüge** | **Fader** (-∞ … +6 dB) mit **Pegelanzeige** · **Panorama**-Drehregler · **Mute/Solo** · **Insert-Effekte:** 3-Band-EQ (Tiefen/Mitten/Höhen), Hochpass, Kompressor · **Sends** auf Hall- und Echo-Bus · **Gruppen**-Zuordnung |
| **Effekt-Busse** | **Hall-Bus** (Raumgröße, Dämpfung) und **Echo-Bus** (Zeit L/R, Rückkopplung, Dämpfung, Ping-Pong) mit Rückweg-Fader – ein gemeinsamer Hall für alle Spuren |
| **Gruppen** | Gruppen-Fader und -Mute wirken auf alle zugeordneten Spuren |
| **Master** | Master-Fader mit Stereo-Pegelanzeige · **Master-EQ** (3 Bänder) · **Summen-Kompressor** · **Limiter** gegen Übersteuerung |
| **Mixdown** | Als WAV/MP3 exportieren oder im Editor öffnen (mit Ausklingen der Effekt-Busse; bei Übersteuerung automatisch auf -1 dB) |
| **Projekte** | Speichern/Öffnen als `Name.mwproj` mit Audio-Ordner `Name-Audio` (verlustfreie 32-Bit-WAVs) |
| **Editor-Brücke** | Doppelklick auf einen Clip öffnet ihn im Editor – nach dem Bearbeiten „In Spur übernehmen“ |

## Noten-Editor (Version 0.5)

Die Registerkarte **„Noten“** bearbeitet Notenclips aus dem Mischpult. Notenspuren spielen ihre Noten mit einem Instrument;
im Mischpult verhalten sie sich wie Audiospuren (Fader, Effekte, Hüllkurven, Mixdown).

| Bereich | Funktionen |
|---|---|
| **Notenspuren** | „+ Notenspur“ im Mischpult · Doppelklick auf eine freie Stelle einer Notenspur legt einen neuen Clip an · Doppelklick auf einen Notenclip öffnet ihn · Notenclips lassen sich teilen, verbinden, zuschneiden und verschieben |
| **Piano-Roll** | Klick setzt eine Note (Ziehen = Länge) · Note ziehen = verschieben (Zeit und Tonhöhe) · rechten Rand ziehen = Länge · Doppel-/Rechtsklick löscht · Umschalt+Ziehen = Auswahlrahmen, Strg+Klick ergänzt · Raster 1/4 … 1/32, Triolen, Einrasten · Klaviatur links zum Vorhören |
| **Anschlag** | Anschlag-Feld unter den Noten: Balken ziehen · „Setzen …“, Crescendo, Decrescendo |
| **Werkzeuge** | **Quantisieren** (mit Stärke) · **Humanisieren** · **Transponieren** (±Halbton, ±Oktave, beliebig; auch Pfeil hoch/runter) · **Notenlängen** (×½, ×2, = Raster, Legato) · **Stimmen aufteilen** (auf mehrere Spuren) · Kopieren/Einfügen · eigenes Rückgängig |
| **Instrumente** | 10 eingebaute Klänge ohne Zusatzdateien: Klavier, E-Piano, Orgel, Streicher, Flächenklang, Synth-Bass, Synth-Lead, Gitarre, Glocken, Schlagzeug (General-MIDI-Belegung) · zusätzlich **SoundFonts (.sf2)** laden, z. B. „GeneralUser GS“ oder „FluidR3 GM“ |
| **Spielen** | **Bildschirmtastatur** (3 Oktaven, Maus) · **Computertastatur** als Klaviatur (Y–M und Q–U, Zahlen = schwarze Tasten) · **MIDI-Keyboard** als Eingang · **Schritt-Aufnahme**: gespielte Töne/Akkorde werden am grünen Cursor eingefügt |
| **MIDI** | MIDI-Dateien importieren (Spuren, Tempo, Taktart, Klänge) und alle Notenspuren als MIDI exportieren |

## Tonhöhe & Spektrum (Version 0.7)

Im Editor gibt es dafür das Menü **„Tonhöhe & Spektrum“**. Alle Werkzeuge wirken auf die Auswahl (ohne Auswahl auf die
ganze Datei), laufen im Hintergrund und lassen sich mit Strg+Z zurücknehmen.

| Bereich | Funktionen |
|---|---|
| **Tonhöhe erkennen** | Zeigt die gesungene/gespielte Note der Auswahl, z. B. „A4 +12 ct (443,1 Hz)“ |
| **Tonhöhe korrigieren** | Verschiebt um einen festen Wert in Cent – vorgeschlagen ist genau der Weg zum nächsten Halbton; die Länge bleibt gleich |
| **Autotune** | Tonart und Tonleiter (chromatisch, Dur, Moll, Pentatonik), Geschwindigkeit (0 ms = Roboter-Effekt, 30–100 ms = natürlich) und Stärke |
| **Tonhöhen-Verlauf** | Parametrische Tonhöhe: von einem Wert zum anderen über die Auswahl (gleichmäßig oder als Kurve), z. B. 0 → -12 Halbtöne als „Plattenspieler-Stopp“ |
| **Stimmeffekte** | Roboter, Helium, Riese, Telefon, Megafon, Unterwasser – mit Mischregler |
| **Spektrogramm** | Zuschaltbar unter der Wellenform: Zeit × Frequenz (logarithmisch), Helligkeit = Lautstärke; geht mit Zoom und Scrollen mit; Klick setzt die Position, Ziehen markiert |
| **Rauschentfernung** | 1. Eine Stelle mit nur Rauschen markieren → „Rauschprofil aus Auswahl lernen“ · 2. „Rauschen entfernen …“ mit Absenkung (dB) und Empfindlichkeit |

## Editor (Funktionen)

| Bereich | Funktionen |
|---|---|
| **Öffnen & Abspielen** | WAV, MP3, FLAC, OGG, AIFF, M4A/AAC, WMA sowie die Tonspur von Videos öffnen (Menü, Strg+O oder Drag & Drop) · **zuletzt geöffnete Dateien** · Wellenform mit Zeitleiste · Abspielen, Pause, Stopp · **Positionsgriff zum Ziehen** (springt auch während der Wiedergabe) · 5 Sekunden vor/zurück |
| **Schneiden & Trimmen** | Bereich mit der Maus markieren · Ausschneiden, Kopieren, Einfügen, Löschen · Auf Auswahl zuschneiden · **Stille einfügen** · **Rückgängig/Wiederholen** (50 Schritte) |
| **Knackfreie Schnitte** | *Bearbeiten → Knackfreie Schnitte* (standardmäßig an): Beim Löschen, Ausschneiden und Einfügen werden die Nahtstellen 4 ms lang übergeblendet – kein Knacken mehr, die Länge bleibt exakt gleich · ausschaltbar für sample-genaue harte Schnitte · Einstellung wird gespeichert |
| **Pausen kürzen** | *Bearbeiten → Pausen kürzen …*: findet Stille (Schwelle in dB, Mindestlänge) und kürzt jede Pause auf eine Wunschlänge – Anfang und Ende der Pause bleiben stehen · Auswahl oder ganze Datei · meldet, wie viele Sekunden gespart wurden |
| **Tempo-Trainer** | *Wiedergabe → Tempo-Trainer …*: Start-, Schritt- und Zieltempo sowie Durchläufe je Stufe – die Schleife wird automatisch schneller, die Statuszeile zeigt Tempo und Durchlauf |
| **Songteile erkennen** | *Tonhöhe & Spektrum → Songteile erkennen*: findet Intro, Strophen, Refrains, Bridge und Outro anhand von Klangmuster (Chroma) und Lautstärke und setzt sie als Marker (Bild↑/Bild↓ springt) – ohne KI |
| **Melodie in Noten** | *Tonhöhe & Spektrum → Melodie in Noten umwandeln …*: einstimmige Aufnahmen (Gesang, Pfeifen, Gitarrenlinie) werden zu Noten – als Notenspur im Mischpult oder als MIDI-Datei, Tempo aus dem Taktraster oder automatisch erkannt, Einrasten auf Sechzehntel/Achtel |
| **Liedtext** | *Ansicht → Liedtext an Marker verteilen …*: Zeile 1 an Marker 1 usw. (Marker beim Abspielen mit M setzen) · *Liedtext groß anzeigen* zeigt die aktuelle und die nächste Zeile über der Wellenform |
| **Stapelverarbeitung** | *Datei → Stapelverarbeitung …*: viele Dateien auf einmal wählen → Stille am Rand abschneiden, Lautstärke angleichen (Spitze -1 dB oder ein LUFS-Ziel), ein-/ausblenden und in ein Format umwandeln · Ergebnis in einen Zielordner, Originale bleiben unverändert · Titelinformationen der Quellen werden übernommen · fehlerhafte Dateien werden einzeln gemeldet |
| **Titelinformationen (Tags)** | *Datei → Titelinformationen …*: Titel, Interpret, Album, Jahr, Genre, Titelnummer, Kommentar und **Cover** (JPEG/PNG) · werden beim Öffnen gelesen und beim Export geschrieben: MP3 (ID3v2.3), FLAC und OGG (Vorbis-Kommentare mit Cover), WAV (LIST/INFO, ohne Cover) |
| **Referenz-Vergleich** | *Effekte → Mit Referenz vergleichen …*: ein fertiges Lieblingsstück wählen → Vergleich von Lautheit und Klangfarbe (15 EQ-Bänder), verständliche Zusammenfassung und **EQ-Vorschlag** zum Übernehmen · **A/B-Hören** (Werkzeugleiste oder Taste **B**): Referenz und eigene Aufnahme gleich laut, Umschalten an derselben Stelle |
| **Mastering-Assistent** | *Effekte → Mastering-Assistent …*: Stil (sanft, ausgewogen, druckvoll) und Ziel (z. B. Spotify -14 LUFS) wählen → Kompressor, Lautheit und Spitzenbegrenzung (-1 dBTP) in einem Schritt · auf Wunsch mit der Klangfarbe aus dem Referenz-Vergleich |
| **Atemgeräusche leiser** | *Stimme & KI → Atemgeräusche leiser …*: findet kurze, leise, rauschige Stellen zwischen Gesang oder Sprache und senkt sie um 3–30 dB ab |
| **Vorher/Nachher** | Werkzeugleiste *Vorher* oder Taste **V**: spielt die Datei, wie sie geöffnet wurde – gleich laut wie der aktuelle Stand, Umschalten an derselben Stelle |
| **Vorschau-Ausschnitt** | *Datei → Vorschau-Ausschnitt speichern …*: 10–90 Sekunden mit Ein- und Ausblenden, automatisch ab dem Refrain (oder der lautesten Stelle) oder ab der Auswahl |
| **Verlauf** | *Bearbeiten → Verlauf …*: alle Bearbeitungsschritte als Liste – direkt zu einem früheren Stand springen und mit Wiederholen zurück |
| **Eigene Tastenkürzel** | *Ansicht → Eigene Tastenkürzel …*: 30 häufige Befehle mit Strg/Alt-Kombinationen oder F1–F12 belegen · gilt zusätzlich zu den festen Kürzeln und hat Vorrang |
| **Stapel-Vorlagen** | Stapelverarbeitung mit Vorlagen „Podcast“, „Album fürs Handy“ und „Archiv (FLAC)“ · eigene Einstellungen als Vorlage speichern |
| **An Markern aufteilen** | *Datei → An Markern aufteilen …*: jeder Abschnitt zwischen zwei Markern wird eine eigene Datei („Konzert 01 – Intro.mp3“, „Konzert 02 – Song 2.mp3“ …) – im gewählten Format, auf Wunsch mit Live-Effekten |
| **Live-Equalizer** | **15 Bänder** von 25 Hz bis 16 kHz (2/3-Oktave, ±12 dB) · Vorverstärkung · 13 Voreinstellungen (Bass-Boost, Rock, Stimme, Loudness …) · **wirkt sofort beim Abspielen** · **Pro-Kanal-EQ:** links und rechts getrennt einstellbar · Ein/Aus für Vorher-/Nachher-Vergleich · „In Audio übernehmen“ · beim Export einrechenbar · Schutz vor Übersteuerung · Einstellung wird gespeichert |
| **Live-Hall** | Freeverb-Hall mit **Drehreglern**: Stärke **pro Kanal** (links/rechts), Raumgröße, Dämpfung · wirkt sofort beim Abspielen · „In Audio übernehmen“ (bei der ganzen Datei mit Ausklingen am Ende) · beim Export einrechenbar |
| **Live-Kompressor** | Schwelle, Verhältnis, Attack, Release, Aufholverstärkung (Drehregler) · Stärke pro Kanal (Parallel-Kompression) · L/R gekoppelt oder getrennt · Anzeige der Pegelreduktion |
| **Übungsmodus** | In der Werkzeugleiste *Üben:* **Tempo** in 5-%-Schritten (25 – 200 %, die Tonhöhe bleibt) und **Ton** in Halbtönen (±12, das Tempo bleibt) – **live beim Abspielen**, die Datei bleibt unverändert · zusammen mit der **Schleife** (Strg+L) wird eine markierte Stelle endlos wiederholt · *Wiedergabe → Übungsmodus …* stellt alles in einem Dialog ein |
| **Akkorde erkennen** | *Tonhöhe & Spektrum → Akkorde erkennen*: Dur- und Moll-Akkorde (z. B. „Am | F | C | G“) erscheinen in einem Streifen über der Wellenform, die Folge steht in der Statuszeile · an Schlägen ausgerichtet, wenn ein Tempo erkannt wird · *Akkorde als Marker setzen* · ohne KI |
| **Taktraster** | *Tonhöhe & Spektrum → Taktraster anzeigen*: Takt- und Schlaglinien mit Taktnummern (Tempo automatisch erkannt) · **Am Raster einrasten** (Alt = frei markieren) · *Taktraster einstellen …* (BPM, Taktart, Verschiebung, Lage der „1“) · **Takte markieren:** 1, 2, 4 oder 8 Takte ab Cursor – ideal mit Schleife und Übungsmodus |
| **Instrumente getrennt regeln** | Menü *Effekte → Instrumente getrennt regeln …*: **Schlagzeug**, **Bass** sowie **Gitarren & Rest** (dazu zählen auch Gesang und Keyboards) getrennt von -40 dB (aus) bis +12 dB · **Schnellwahl:** ohne Schlagzeug, ohne Bass, ohne Gitarren & Rest, nur Schlagzeug, nur Bass – ideal zum Mitspielen · einstellbare Bass-Grenze · **ohne KI** und ohne Download · auf Wunsch **als drei Spuren in einer Gruppe ins Mischpult**, um beim Abspielen mit den Fadern zu regeln · Grenze: keine perfekte Trennung, ausgeschaltete Anteile können leise durchklingen |
| **Filter** | Hochpass und Tiefpass (24 dB/Oktave) – z. B. gegen Brummen oder Rauschen |
| **Verzerrung** | Overdrive (warm), Fuzz (hart), Bitcrusher (Lo-Fi) · Drive, Ton, Stärke pro Kanal |
| **Chorus & Flanger** | Tempo, Tiefe (Flanger: Rückkopplung) · Stärke pro Kanal · L/R versetzt moduliert für mehr Breite |
| **Live-Echo** | Zeit und Stärke pro Kanal (20–2000 ms) · Rückkopplung · Dämpfung (Bandecho-Charakter) · **Ping-Pong** · weiches Gleiten bei Zeitänderungen |
| **Live-Spektrum** | Frequenzspektrum der Wiedergabe *nach* dem EQ in Echtzeit (60 Bänder, 20 Hz–20 kHz) · bei Stereo links/rechts getrennt · darübergelegte EQ-Kurve · jede Spalte steht genau über ihrem EQ-Regler |
| **Stereo-Kanäle** | Wellenform in getrennten Spuren (L blau, R rosa) · Effekte wahlweise nur auf links oder rechts · einzelne Kanäle beim Abhören stummschalten · als zwei Mono-Dateien exportieren (`…_L` / `…_R`) · nur einen Kanal behalten (Stereo → Mono) |
| **Tempo & Tonhöhe** | Time-Stretching 50–200 % ohne Tonhöhenänderung · Pitch-Shifting ±12 Halbtöne ohne Tempoänderung · beides kombinierbar · **pro Kanal verschieden** (wird ein Kanal länger, wird der andere am Ende des Stücks mit Stille aufgefüllt) |
| **Weitere Effekte** | Lautstärke ändern (±24 dB) · Normalisieren (-1 dB) · Einblenden/Ausblenden (Fade In/Out) · Umkehren · Stummschalten |
| **Export** | WAV (16 Bit) · MP3 (192 kbit/s, über den in Windows eingebauten Encoder) |
| **Ansicht** | Zoomen mit Strg+Mausrad · Scrollen mit dem Mausrad · Ansicht folgt beim Abspielen |

## Bedienung

| Aktion | Maus / Taste |
|---|---|
| Cursor setzen | Klick in die Wellenform |
| Bereich markieren | Klicken und ziehen |
| Auswahl erweitern | Umschalt + Klick |
| Abspielen / Pause | Leertaste |
| Stopp | Esc |
| Editor ↔ Mischpult | Registerkarten oben (Leertaste, Esc, Strg+←/→ gelten für die sichtbare Ansicht) |
| Projekt speichern (Mischpult) | Strg+S |
| Clip löschen (Mischpult) | Entf |
| Clip teilen (Mischpult) | Strg+T (an der Abspielposition) |
| Clip auf andere Spur (Mischpult) | Clip nach oben/unten ziehen |
| Loop-Bereich festlegen (Mischpult) | Umschalt + Ziehen in der Spuransicht |
| Rückgängig im Mischpult | Strg+Z / Strg+Y (gilt für die sichtbare Ansicht) |
| Hüllkurven-Punkt setzen / löschen | Knopf „Hüllkurven“ an, dann Klick / Doppel- oder Rechtsklick |
| Noten spielen (Noten-Reiter) | Computertastatur: Y S X D C V G B H N J M (untere Oktave), Q 2 W 3 E R 5 T 6 Z 7 U (obere) |
| Noten: Rückgängig, Auswahl, Kopieren | Strg+Z / Strg+Y, Strg+A, Strg+C / Strg+X / Strg+V, Entf |
| Noten transponieren | Pfeil hoch/runter (mit Umschalt: Oktave) |
| Aufnahme starten/beenden | Strg+R (oder Leertaste/Esc zum Beenden) |
| Position verschieben | roten Griff ▼ in der Zeitleiste ziehen oder in die Zeitleiste klicken |
| 5 Sekunden vor / zurück | Strg+→ / Strg+← |
| Schleife (Loop) ein/aus | Strg+L oder 🔁 in der Werkzeugleiste |
| Wiedergabegerät wählen | Menü *Wiedergabe → Wiedergabegerät* |
| Zum Anfang / Ende | Pos1 / Ende |
| Zoomen / Scrollen | Strg + Mausrad / Mausrad |
| Öffnen / Exportieren | Strg+O / Strg+E |
| Rückgängig / Wiederholen | Strg+Z / Strg+Y |
| Ausschneiden / Kopieren / Einfügen | Strg+X / Strg+C / Strg+V |
| Löschen | Entf |
| Alles auswählen / Zuschneiden | Strg+A / Strg+T |
| Equalizer ein-/ausblenden | Strg+Umschalt+E |
| Mehrere Clips wählen (Mischpult) | Strg+Klick oder Rahmen in einer freien Fläche aufziehen · Strg+A = alle |
| Clips kopieren / ausschneiden / einfügen (Mischpult) | Strg+C / Strg+X / Strg+V (an der Abspielposition) · Strg+D = direkt dahinter wiederholen |
| Ein-/Ausblenden (Mischpult) | weiße Griffe oben links/rechts am Clip ziehen |
| Spuren sortieren, Farbe, Höhe (Mischpult) | Spurnamen ziehen · Rechtsklick auf den Spurnamen |
| Marker setzen | M (Editor und Mischpult) |
| A/B: Referenz ↔ eigene Aufnahme | B (nach *Effekte → Mit Referenz vergleichen*) |
| Zum vorherigen / nächsten Marker | Bild↑ / Bild↓ |
| Marker verschieben / umbenennen / löschen | Fähnchen ziehen / Doppelklick / Rechtsklick |
| Frequenzbereich markieren (Spektrogramm) | Strg + Ziehen – für *Reparieren → Störgeräusch entfernen* |
| Spektraler Radierer (Markierung ersetzen) | Umschalt+Entf |
| Handbuch | F1 (Menü *Hilfe*; dort auch alle Tastenkürzel) |
| EQ-Regler auf 0 dB | Doppelklick auf den Regler |
| Drehregler (Hall) | hoch/runter ziehen (mit Umschalt feiner) · Mausrad · Pfeiltasten · Doppelklick = Standardwert |

> **Tipp:** Ist nichts markiert, wirken *Lautstärke* und *Normalisieren* auf die ganze Datei.
> *Abspielen* spielt die Auswahl, oder ab dem Cursor bis zum Ende.
> Der **Live-Equalizer** unter der Wellenform wirkt sofort auf die Wiedergabe. Deine Datei ändert er erst,
> wenn du auf *In Audio übernehmen* klickst; beim Exportieren fragt MusicWorker, ob er eingerechnet werden soll.
> Darüber zeigt das **Live-Spektrum**, was gerade zu hören ist (Stereo: blau = links, rosa = rechts), und in Orange die eingestellte EQ-Kurve.
>
> **Weitere Effekte:** Über dem EQ liegen Filter, Verzerrung, Kompressor, Chorus, Flanger, Echo und Hall
> als gleich hohe Felder mit Drehreglern – alle gleichzeitig sichtbar und sofort hörbar (auf schmalen Fenstern
> rutschen Felder in eine zweite Reihe). Ein grüner Punkt zeigt, welcher Effekt gerade wirkt. Reihenfolge der
> Live-Kette: Filter → EQ → Verzerrung → Kompressor → Chorus → Flanger → Echo → Hall.
>
> **Pro-Kanal-EQ:** Mit „Links/rechts getrennt“ bekommt jeder Kanal seinen eigenen Equalizer. Über *Einstellen [L] [R]*
> wählst du, welchen die Regler gerade zeigen; im Spektrum erscheinen beide Kurven (L blau, R rosa).
>
> **Stereo:** In der Werkzeugleiste „Kanäle“ legst du mit *Bearbeiten [L] [R]* fest, worauf Effekte wirken
> (die Auswahl wird nur in diesen Spuren markiert), und mit *Hören [L] [R]*, welche Kanäle beim Abspielen zu hören sind.
> Schneiden und Einfügen betreffen immer beide Kanäle. *Tempo & Tonhöhe* lässt sich im Dialog
> „Links und rechts getrennt“ einstellen; wird dabei ein Kanal länger, füllt MusicWorker den anderen
> am Ende des Stücks mit Stille auf.

## Loslegen

### Fertige Version herunterladen
Die aktuelle Version gibt es unter **[Releases](https://github.com/PSanne/MusicWorker/releases/latest)**:

- **Setup (empfohlen):** `MusicWorker-Setup-….exe` herunterladen und starten. Installiert ohne Administratorrechte,
  legt einen Startmenü-Eintrag (auf Wunsch auch eine Desktop-Verknüpfung) an und verknüpft Projekte (`.mwproj`),
  sodass sie sich per Doppelklick öffnen. Deinstallieren über Windows-Einstellungen → Apps.
- **Ohne Installation:** ZIP-Datei herunterladen, entpacken, `MusicWorker.exe` starten.

Es muss kein .NET installiert sein. Warnt Windows SmartScreen: „Weitere Informationen“ → „Trotzdem ausführen“.

Zwischenstände aus jedem Push findest du außerdem unter
**Actions → „Build & Test“ → Lauf auswählen → Artifacts** (nur angemeldet sichtbar, 90 Tage aufbewahrt).

### Neue Version veröffentlichen
1. Version in `Directory.Build.props` anpassen und committen.
2. Auf GitHub **Actions → „Release“ → „Run workflow“** öffnen, Versionsnummer (z. B. `0.2.0`) eingeben und starten.

GitHub baut und testet dann automatisch, legt die Versionsmarke `v0.2.0` an und veröffentlicht das Release
mit ZIP-Download. Alternativ startet das Release auch, wenn eine Marke wie `v0.2.0` per `git push` hochgeladen wird.

### Selbst bauen
Voraussetzungen: Windows 10/11 und das [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
(oder Visual Studio 2022 mit der Workload „.NET-Desktopentwicklung“).

```powershell
git clone https://github.com/PSanne/MusicWorker.git
cd MusicWorker
dotnet run --project src/MusicWorker.App
```

In Visual Studio: `MusicWorker.sln` öffnen, **MusicWorker.App** als Startprojekt wählen und **F5** drücken.

Tests ausführen:

```powershell
dotnet test
```

## Projektstruktur

```
MusicWorker.sln
├─ docs/Handbuch.pdf             Handbuch (wird mit dem Programm installiert, Taste F1)
├─ installer/                    Setup-Skript (Inno Setup), wird beim Release automatisch gebaut
├─ src/
│  ├─ MusicWorker.Core/          Plattformunabhängiger Kern (ohne UI, voll testbar)
│  │  ├─ Audio/                  AudioBuffer (unveränderlich), Dezibel-Umrechnung, Marker in WAV-Dateien (cue/labl), FLAC (eigener Kodierer/Dekodierer), OGG Vorbis, Titelinformationen (ID3, Vorbis-Kommentare, LIST/INFO)
│  │  ├─ Editing/                AudioEditor, Auswahl, Rückgängig/Wiederholen (Command-Pattern), Marker, Schnittwerkzeuge, Stapelverarbeitung
│  │  ├─ Persistence/            Automatische Sicherung & Wiederherstellung, Update-Prüfung (Versionsvergleich), eigene Presets
│  │  ├─ Recording/              Takes & Comping (Zusammenstellen mit Überblendung), Metronom, Zuordnung von Aufnahmen zur Zeitleiste
│  │  ├─ Notes/                  Noten (Ticks), Quantisieren, Humanisieren, Transponieren, Stimmaufteilung, MIDI-Dateien lesen/schreiben
│  │  ├─ Synthesis/              Eingebauter Synthesizer (10 Instrumente), SoundFont-Wiedergabe, Noten → Audio
│  │  ├─ Mixing/                 Misch-Engine: Spuren, Panorama, Fader, Gruppen, Sends, Effekt-Busse, Inserts, Hüllkurven, Auto-Absenkung, Master, Mixdown, Einzelspuren
│  │  ├─ Dsp/                    Biquad-Filter, 15-Band-Equalizer, Kompressor, Echo, Hall (Freeverb), FFT/STFT & Spektrumanalyse, Zeitstreckung (WSOLA), Resampler, Tonhöhenerkennung (YIN), Pitch-Shifter, Rauschentfernung, Lautheit (LUFS) & echte Spitzen, Noise-Gate, Tremolo, Phaser, Stereo-Breite, Bandsättigung, Knackser-Entfernung, spektrale Reparatur, Declipper, Brumm-Entferner
│  │  ├─ Effects/                Lautstärke, Normalisieren, Fades, Equalizer, Tempo/Tonhöhe, Umkehren, Autotune, Tonhöhen-Verlauf, Stimmeffekte
│  │  └─ Visualization/          Wellenform-Spitzen, Spektrogramm
│  └─ MusicWorker.App/           WPF-Anwendung (MVVM)
│     ├─ Audio/                  Laden, Wiedergabe, Export und Live-Equalizer mit NAudio
│     ├─ Controls/               Wellenform, Spuransicht (Timeline), Piano-Roll, Bildschirmtastatur, Live-Spektrum, Drehregler
│     ├─ ViewModels/             MainViewModel, MixerViewModel, Spuren/Gruppen/Busse (CommunityToolkit.Mvvm)
│     ├─ Services/               Dialoge, gespeicherte Einstellungen, Projektdateien
│     └─ Views/                  Equalizer, Tempo & Tonhöhe, Eingabedialoge
└─ tests/
   └─ MusicWorker.Core.Tests/    xUnit-Tests für den Kern
```

**Architektur in Kürze:** Audio wird als unveränderlicher `AudioBuffer` (32-Bit-Float) gehalten.
Jede Bearbeitung ist ein `IEditCommand`, das nur den betroffenen Ausschnitt speichert. Das macht
Rückgängig/Wiederholen speichersparend und robust. Die gesamte Logik steckt in `MusicWorker.Core`,
die Oberfläche nur in `MusicWorker.App`. So können Mehrspur- und Noten-Editor später denselben Kern nutzen.

## Fahrplan

- [x] **v0.1 – Audio-Editor:** Öffnen, Abspielen, Schneiden, Effekte, Export
- [x] **v0.2 – Komfort & Klang:** 15-Band-Live-Equalizer mit Live-Spektrum, Live-Hall, -Kompressor und -Echo pro Kanal, Stereo-Kanäle getrennt anzeigen/bearbeiten/exportieren, Tempo/Tonhöhe, Stille einfügen, Umkehren, Stummschalten, zuletzt geöffnete Dateien
- [x] **v0.3 – Mehrspur-Mischpult:** mehrere Spuren, Clips verschieben, Fader, Panning, Mute/Solo pro Spur, Sends & Effekt-Busse, Gruppen, Mixdown, Projekte speichern/laden
- [x] **v0.3.1 – Effekte & Komfort:** Chorus, Flanger, Verzerrung (Overdrive, Fuzz, Bitcrusher), Hochpass/Tiefpass-Filter, Wiedergabegerät wählen, Loop-Wiedergabe
- [x] **v0.3.2 – Schnitt im Mischpult:** Trenner hinzufügen / Clip-Trennung, Clip-Zusammenführung, Clip-Mischung, Crossfade zwischen Clips, Auto-Zuschnitt (Stille an Anfang/Ende entfernen), Rasterlinien mit Tempo/Takt und Einrasten, Loop-Bereich, Mixtape (Songs automatisch mit Überblendung aneinanderreihen), Insert- und Master-Effekte, Rückgängig im Mischpult, Clips zwischen Spuren verschieben
- [x] **v0.4 – Automation & Dynamik:** Hüllkurven für Lautstärke, Panorama und Effektparameter (Hall-/Echo-Send, Hochpass); Auto-Absenkung (Musik wird leiser, sobald die Stimme einsetzt)
- [x] **v0.5 – Noten, MIDI & Instrumente:** Piano-Roll, Bildschirmtastatur, Notenlängen-Anpassung, Quantisieren, Humanisierung, Anschlagstärke-Panel, Transponieren, Stimmaufteilung (Noten auf Stimmen verteilen), frei verfügbare SoundFont-Instrumente
- [x] **v0.6 – Aufnahme:** Record, Neuaufnahme (Punch-In), Metronom, Takes mit Comping-Tool (inkl. Clear-Comp)
- [x] **v0.7 – Tonhöhe & Spektrum:** Autotune, Tonhöhen-Korrektur, parametrische Tonhöhe, Stimmeffekte, Spektrogramm (Wasserfall-Ansicht der Fourier-Transformation), spektrale Rauschentfernung
- [x] **v0.8 – Sicherheit & Hilfe (Sprint 1):** automatische Sicherung mit Wiederherstellung, Marker in Editor und Mischpult, Hilfe-Menü mit Handbuch (PDF) und Tastenkürzeln, Update-Hinweis
- [x] **v0.9 – Lautheit & Export (Sprint 2):** LUFS-Messung und -Normalisierung, FLAC/OGG/M4A, Einzelspuren (Stems), Ton aus Videos
- [x] **v0.10 – Mischpult-Komfort (Sprint 3):** Fade-Griffe am Clip, Mehrfachauswahl, Kopieren/Einfügen von Clips, Spuren sortieren, Farben, Spurhöhe
- [x] **v0.11 – Presets & Effekte (Sprint 4):** eigene und fertige Presets, Noise-Gate, Tremolo, Phaser, Stereo-Verbreiterung, Bandsättigung
- [x] **v0.12 – Restaurierung (Sprint 5):** Knackser- und Klickentfernung, spektrale Reparatur
- [x] **v0.13 – Musik-Assistent (Sprint 6):** Tempo- und Tonart-Erkennung, Tempospur, Akkorde, Arpeggiator, Schlagzeug-Raster
- [x] **v0.14 – Notenblatt & Aufnahme (Sprint 7):** Notenblatt mit Druck/PDF, Aufnahme mit geringer Latenz und Mithören
- [x] **v0.15 – Stimme & KI (Sprint 8):** De-Esser, Tonhöhe mit Formanterhalt, KI-Gesangstrennung
- [x] **v1.0 – Feinschliff (Sprint 9):** Handbuch auf den neuen Stand, Gesamttest
- [x] **v1.1 – Dunkles Design:** Umschalten zwischen Hell, Dunkel und „Wie Windows“
- [x] **v1.2 – .NET 10:** Umstellung auf die aktuelle Langzeit-Version von .NET
- [x] **v1.3 – Aufnahmen abgleichen:** mehrere Aufnahmen automatisch synchronisieren (Versatz und Drift)
- [x] **v1.4 – Gruppen-Equalizer:** mehrere Spuren gemeinsam entzerren
- [x] **v1.5 – Einfügen aus anderen Aufnahmen:** Einfügen über Dateigrenzen, Einfügen und mischen, gemeinsame Zwischenablage mit dem Mischpult
- [x] **v1.6 – Instrumente getrennt regeln:** Schlagzeug, Bass sowie Gitarren & Rest ohne KI trennen und regeln, Schnellwahl (z. B. „Ohne Schlagzeug“), drei Spuren im Mischpult
- [x] **v1.7 – Üben:** Übungsmodus (Tempo 25 – 200 %, Tonhöhe ±12 Halbtöne live), Akkorde erkennen, Taktraster mit Einrasten und „Takte markieren“
- [x] **v1.8 – Schneiden:** knackfreie Schnitte, Pausen kürzen, an Markern aufteilen
- [x] **v1.9 – Reparieren:** Übersteuerung reparieren, Brummen entfernen, spektraler Radierer
- [x] **v1.10 – Komfort:** Stapelverarbeitung, Titelinformationen mit Cover, Referenz-Vergleich mit EQ-Vorschlag und A/B
- [x] **v1.11 – Üben & Verstehen:** Tempo-Trainer, Songteile erkennen, Melodie in Noten, Liedtext mitlaufen lassen
- [x] **v1.12 – Klang & Bedienung:** Mastering-Assistent, Atemgeräusche, Vorher/Nachher, Vorschau-Ausschnitt, Verlauf, eigene Tastenkürzel, Stapel-Vorlagen
- [ ] **Danach – Aussehen:** weitere Gestaltung der Oberfläche (übernimmt der Auftraggeber)

Den Sprint-Plan mit Status gibt es auch als Board in Miro (*MusicWorker – Sprint-Plan*).

## Entscheidungen

Hier halte ich fest, wie ich bei offenen Fragen entschieden habe – und warum. So bleibt nachvollziehbar,
was bewusst so gebaut ist und was sich später leicht ändern lässt.

### v0.3.2 – Schnitt im Mischpult
- **Rückgängig im Mischpult speichert den ganzen Mischpult-Zustand (max. 50 Schritte).** Das Audio selbst wird
  dabei nicht kopiert, nur Verweise darauf (Audio ist unveränderlich) – deshalb ist das speichersparend und
  zuverlässig, auch für Aktionen wie „Zusammenmischen“, die viele Spuren auf einmal ändern.
- **Überblendungen entstehen automatisch, sobald sich zwei Clips überlappen** (mit gleicher Leistung, also ohne
  Lautstärkeloch). Grund: Das ist die intuitivste Bedienung – Clip überlappend ziehen, fertig. Ein eigener
  Überblend-Dialog wäre nur ein zusätzlicher Schritt.
- **Zusammenmischen schaltet die Quellspuren stumm statt sie zu löschen.** So geht nichts verloren und man kann
  jederzeit vergleichen oder mit Strg+Z zurück.

### v0.4 – Automation & Dynamik
- **Die Lautstärke-Hüllkurve wirkt zusätzlich zum Fader** (0 dB = Fader-Stellung). Grund: Der Fader bleibt
  nutzbar, um die ganze Spur lauter oder leiser zu machen, ohne die Kurve neu zeichnen zu müssen.
- **Panorama-, Send- und Hochpass-Hüllkurven ersetzen den jeweiligen Regler**, solange es Punkte gibt.
  Grund: Ein „zusätzliches“ Panorama ist kaum vorstellbar. Ohne Kurve (oder nach „Kurve löschen“) gilt wieder
  der Regler; die gestrichelte Linie zeigt dann dessen Stellung.
- **Hüllkurven gehören zur Spur, nicht zum Clip** – wie in den gängigen Musikprogrammen. Grund: Clips lassen sich
  teilen, verbinden und austauschen, ohne dass die Automation verloren geht. Folge: Verschiebt man einen Clip,
  bleibt die Kurve an ihrer Stelle.
- **Als „Effektparameter“ lassen sich Hall-Send, Echo-Send und die Hochpass-Frequenz automatisieren.**
  Grund: Das sind die in der Praxis häufigsten Fahrten (Hall nur im Refrain, Filter-Aufblende). Weitere Ziele
  lassen sich im Kern (`AutomationTarget`) leicht ergänzen.
- **Die Kurve liegt direkt über der Spurbahn statt in eigenen Automationsbahnen.** Grund: Die Spuransicht bleibt
  kompakt; welche Kurve sichtbar ist, wählt man pro Spur. Clips werden im Hüllkurven-Modus abgedunkelt, damit
  keine Verwechslung mit dem Verschieben von Clips entsteht.
- **Die Hochpass-Kurve verläuft logarithmisch** (gleiche Abstände = gleiche Tonschritte). Grund: So klingt eine
  Filterfahrt gleichmäßig; linear würde sie unten kaum und oben sehr schnell wirken.
- **Hüllkurven werden alle 64 Samples (≈ 1,5 ms) ausgewertet und dazwischen übergeblendet.** Grund: knackfrei
  und trotzdem sparsam für die Live-Wiedergabe.
- **Auto-Absenkung ist allgemein gehalten („Absenken durch“ eine beliebige Spur)**, nicht nur für Sprache.
  Grund: Dieselbe Technik dient auch für Musik (z. B. Bass weicht der Bassdrum aus). Einschwing- und
  Rückkehrzeit sind fest (40 ms / 600 ms), damit nur zwei verständliche Regler nötig sind: Stärke und Schwelle.
- **Die Absenkung wird aus der Quellspur nach deren Fader berechnet.** Grund: Ist die Quellspur stumm oder
  heruntergezogen, soll sie auch nichts absenken.

### v0.5 – Noten, MIDI & Instrumente
- **Eingebauter Synthesizer statt mitgelieferter Klangdateien.** Grund: SoundFonts sind 30–150 MB groß und haben
  teils unklare Lizenzen. Die zehn eingebauten Klänge (Klavier, E-Piano, Orgel …) funktionieren sofort, ohne
  Download, und klingen auf jedem Rechner gleich. Für realistischere Klänge kann man **zusätzlich eigene SoundFonts
  (.sf2)** laden (über die freie Bibliothek MeltySynth, MIT-Lizenz); fehlt eine SoundFont später, wird automatisch
  das eingebaute Instrument verwendet.
- **Noten werden in musikalischer Zeit gespeichert** (480 Ticks pro Viertelnote, wie in MIDI). Grund: Ändert man
  das Tempo, bleiben die Noten auf ihren Schlägen – nur die Clip-Startpunkte im Mischpult bleiben in Sekunden.
- **Notenclips werden im Hintergrund in Audio umgerechnet** statt live synthetisiert. Grund: So funktionieren
  Fader, Effekte, Hüllkurven, Auto-Absenkung, Zusammenmischen und Mixdown ohne jede Sonderbehandlung, und die
  Wiedergabe ruckelt nie. Nach einer Änderung dauert es etwa 0,2 Sekunden, bis sie zu hören ist; vor Mixdown und
  Export wird immer auf den aktuellen Stand gewartet.
- **Das Instrument gehört zur Spur, nicht zum Clip** – wie in gängigen Musikprogrammen. Notenclips lassen sich
  daher nur auf Notenspuren ziehen, Audioclips nur auf Audiospuren.
- **Notenclips werden beim Überlappen nicht übergeblendet**, und der Ausklang eines Instruments darf über das
  Clip-Ende hinausklingen. Grund: Bei Noten wäre eine Überblendung hörbar falsch (abgeschnittener Nachhall).
- **Piano-Roll statt klassischer Notenschrift.** Grund: Notensatz (Pausen, Balken, Vorzeichen, Bindebögen) ist sehr
  aufwendig und für das Bearbeiten weniger direkt; die Piano-Roll ist der Standard in Musikprogrammen. Eine
  Notenschrift-Ansicht wäre eine mögliche spätere Erweiterung.
- **Computertastatur wie bei „Trackern“:** untere Buchstabenreihe Y–M = eine Oktave, obere Reihe Q–U = die nächste,
  Zahlen = schwarze Tasten (für QWERTZ ausgelegt). Grund: zwei spielbare Oktaven ganz ohne MIDI-Keyboard.
- **Schritt-Aufnahme jetzt, Echtzeit-Aufnahme mit v0.6.** Grund: Schritt für Schritt eingeben braucht kein
  Timing-Gefühl und passt zum Editor; Aufnehmen in Echtzeit gehört zum Thema „Aufnahme“.
- **Stimmaufteilung erzeugt neue Spuren**, die ursprüngliche Spur wird nur stummgeschaltet. Grund: Jede Stimme
  lässt sich so einzeln mischen oder umbesetzen, und nichts geht verloren (Strg+Z).
- **Rückgängig im Noten-Editor ist fein (jede Änderung), im Mischpult zählt eine Notenbearbeitung als ein Schritt.**
  Grund: Beim Komponieren braucht man kleine Schritte, im Mischpult bleibt die Liste übersichtlich.
- **MIDI-Import:** Ein leeres Projekt übernimmt Tempo und Taktart der Datei; General-MIDI-Klänge werden dem
  passenden eingebauten Instrument zugeordnet. Tempowechsel innerhalb der Datei werden (noch) nicht übernommen –
  es gilt das erste Tempo.
- **„Neues Projekt“ setzt Tempo und Taktart auf 120 BPM, 4/4 zurück** (bisher blieben die alten Werte stehen).

### v0.6 – Aufnahme
- **Aufgenommen wird über die Windows-Standardschnittstelle** (16 Bit, in der Abtastrate des Projekts). Grund: Das
  funktioniert mit jedem Mikrofon, Headset und Audio-Interface ohne zusätzliche Treiber. ASIO (für sehr kurze
  Verzögerungen und viele Eingänge gleichzeitig) wäre eine mögliche spätere Erweiterung.
- **Latenzausgleich als einstellbarer Wert** (Standard 60 ms, Menü *Wiedergabe*) statt automatischer Messung.
  Grund: Die tatsächliche Verzögerung von Aus- und Eingang hängt von Gerät und Treiber ab und lässt sich nicht
  zuverlässig auslesen. Der Dialog erklärt, wie man den Wert mit dem Metronom prüft.
- **Kein Mithören des Eingangs über das Programm.** Grund: Über die Standardschnittstelle käme das eigene Signal
  hörbar verzögert zurück – das stört beim Singen und Spielen. Besser direkt am Interface/Headset mithören.
  Die Pegelanzeige zeigt den Eingang, sobald eine Audiospur scharfgeschaltet ist.
- **Aufnahmen werden über die gemerkten Sprünge der Wiedergabe der Zeitleiste zugeordnet.** Grund: So landen sie
  auch mit Vorzähler, nach einem Sprung mit dem roten Griff und bei Loop-Durchgängen exakt an der richtigen Stelle.
- **Eine Audiospur und eine Notenspur können gleichzeitig aufnehmen** (jeweils die erste scharfgeschaltete).
  Grund: Ein Eingangsgerät liefert ein Signal; mehrere Eingänge gleichzeitig wären ein ASIO-Thema.
- **Wer über einen vorhandenen Clip aufnimmt, bekommt Takes** – nichts wird überschrieben. Der neue Take klingt
  dort, wo er aufgenommen wurde; im Comping lässt sich jede Stelle aus jedem Take wählen.
- **Punch-In nutzt den Loop-Bereich** (ein Bereich weniger zu verwalten) und spielt einen Takt Vorlauf. Ist Loop
  zusätzlich eingeschaltet, wird jeder Durchgang ein eigener Take („Loop-Aufnahme“) – ideal, um eine schwierige
  Stelle mehrmals hintereinander einzuspielen.
- **Comping in einem eigenen Fenster mit „Swipe-Comping“** (über einen Take ziehen). Grund: Die Spuransicht bleibt
  übersichtlich, und im Fenster haben alle Takes genug Platz. An den Schnittstellen wird 10 ms übergeblendet –
  kurz genug für präzise Schnitte, lang genug gegen Knackser. **Clear-Comp** setzt die Zusammenstellung auf den
  gewählten Take zurück.
- **Teilen, Verbinden, Zuschneiden und Bearbeiten im Editor fügen die Takes vorher zusammen** (mit Strg+Z
  umkehrbar). Grund: Takes über geschnittene Clips hinweg zu verwalten wäre fehleranfällig und kaum zu durchschauen.
- **Echtzeit-Aufnahme von Noten mischt in einen vorhandenen Notenclip hinein** (Overdub) statt ihn zu ersetzen.
  Grund: Schicht für Schicht einspielen (z. B. erst Bassdrum, dann Hi-Hat) ist der häufigste Fall; Unerwünschtes
  löscht man danach im Noten-Editor.
- **Das Metronom klingt nur bei der Wiedergabe, nie im Mixdown**; der Vorzähler klickt immer (auch ohne Metronom).
- **Strg+R im Editor-Reiter wechselt ins Mischpult** und startet dort die Aufnahme – aufgenommen wird immer ins Projekt.

### v0.7 – Tonhöhe & Spektrum
- **Tonhöhenerkennung nach dem YIN-Verfahren.** Grund: bewährt und robust gerade bei Gesang; zur Beschleunigung wird
  auf etwa 11 kHz heruntergerechnet (Grundtöne 70 – 1000 Hz). Grenze: Erkannt wird eine Stimme bzw. ein einzelnes
  Instrument – bei Akkorden oder einem ganzen Mix gibt es keine eindeutige Tonhöhe.
- **Ein stufenlos steuerbarer Pitch-Shifter** (zwei überblendete Lesezeiger in einer Verzögerungsleitung) für
  Autotune, Korrektur, Verläufe und Stimmeffekte. Grund: Er erlaubt eine sich laufend ändernde Tonhöhe ohne
  Längenänderung und ist schnell. Die Klangfarbe wird mitverschoben: Korrekturen bis etwa ±3 Halbtöne klingen
  natürlich, große Sprünge klingen nach „Micky Maus“ bzw. „Riese“ – bei den Stimmeffekten ist genau das gewollt.
  Formant-erhaltende Verfahren wären eine mögliche spätere Verbesserung.
- **Autotune wird auf die Auswahl angewendet, nicht live beim Abspielen.** Grund: Die Analyse ist so genauer, die
  Wiedergabe bleibt leichtgängig, und das Ergebnis ist mit Strg+Z umkehrbar. Die Einstellungen werden bis zum
  nächsten Aufruf gemerkt.
- **„Parametrische Tonhöhe“ ist als Tonhöhen-Verlauf umgesetzt** (Anfangswert, Endwert, Kurvenform). Grund: Damit
  sind die typischen Anwendungen (Stopp-Effekt, Hineingleiten, Sirene) mit drei verständlichen Einstellungen
  abgedeckt. Eine frei zeichenbare Tonhöhenkurve wäre eine Erweiterung im Stil der Hüllkurven.
- **Die Tonhöhen-Korrektur schlägt den Weg zum nächsten Halbton vor** (in Cent) – man kann ihn übernehmen oder ändern.
- **Spektrogramm als Bereich unter der Wellenform** statt eines reinen Live-Wasserfalls. Grund: Zum Bearbeiten will
  man sehen, *wo* im Stück etwas passiert (Brummen, Zischlaute, Störgeräusche) und es direkt markieren. Deshalb zeigt
  es denselben Ausschnitt wie die Wellenform (Zoom und Scrollen gehen mit), mit logarithmischer Frequenzachse und
  einer gut lesbaren Farbskala („Magma“). Das Live-Spektrum beim Abspielen bleibt zusätzlich erhalten.
- **Rauschentfernung in zwei Schritten: erst Rauschprofil lernen, dann entfernen.** Grund: So weiß das Programm genau,
  was Rauschen ist, statt es zu raten – das ist zuverlässiger und schont das Nutzsignal. Die Absenkung wird über Zeit
  und Frequenz geglättet, damit kein „Zwitschern“ (Musical Noise) entsteht.
- **Stimmeffekte als feste Voreinstellungen mit Mischregler.** Grund: Stimmfunktionen haben für dieses Projekt
  geringere Priorität – deshalb bewusst einfach gehalten, aber sofort brauchbar.

### v0.7.1 – Anordnung der Effekte (auf Wunsch)
- **Die Effektfelder stehen über dem Equalizer, alle gleich hoch, die Regler auf einer Linie.** Grund: So sind alle
  Effekte ohne seitliches Scrollen sichtbar und wirken aufgeräumt. Auf schmalen Fenstern rutschen Felder in eine
  zweite Reihe, statt abgeschnitten zu werden.
- **Der Effektbereich nimmt höchstens 70 % der Höhe ein** (sonst scrollt er senkrecht). Grund: Die Wellenform bleibt
  auch auf kleineren Bildschirmen bedienbar. Ist das Spektrogramm eingeschaltet, teilen sich Wellenform und
  Spektrogramm den übrigen Platz zu gleichen Teilen.

### v0.7.2 – Setup
- **Das Setup wird mit Inno Setup gebaut** (kostenlos, seit vielen Jahren bewährt) – automatisch bei jedem Release,
  neben dem ZIP. Grund: Ein klassisches Setup mit Startmenü-Eintrag und Deinstallation ist für Windows-Nutzer am
  vertrautesten; MSI-Pakete wären aufwendiger und bringen für eine Einzelplatz-Anwendung keinen Vorteil.
- **Installation ohne Administratorrechte** (in den eigenen Benutzerordner); wer möchte, kann im Setup „für alle
  Benutzer“ wählen. Grund: Kein UAC-Dialog nötig, und Updates lassen sich einfach drüberinstallieren.
- **Nur Projekte (`.mwproj`) werden mit MusicWorker verknüpft, keine Audioformate.** Grund: MP3 & Co. sollen weiter
  mit dem gewohnten Player aufgehen; „Öffnen mit → MusicWorker“ funktioniert für Audiodateien trotzdem.
- **Setup und Programm sind nicht digital signiert.** Grund: Ein Code-Signing-Zertifikat kostet jährlich Geld;
  deshalb kann Windows SmartScreen beim ersten Start warnen.

### v0.7.3 – Fehlerbehebung Aufnahme
- **Beim Aufnehmen läuft die Wiedergabe über das Projektende hinaus weiter, bis du *Stopp* drückst.** Vorher endete
  eine Aufnahme in einem leeren Projekt (oder hinter dem letzten Clip) sofort wieder. Grund: Beim Aufnehmen weiß
  MusicWorker vorher nicht, wie lang die Aufnahme wird – beim reinen Abspielen stoppt es weiterhin am Projektende.

### v0.8 – Sprint-Plan, Sicherheit & Hilfe
- **Reihenfolge der Sprints:** Zuerst kommt, was jede Sitzung betrifft und Arbeit schützt (Sicherung, Marker, Hilfe),
  dann was jedes fertige Stück braucht (Lautheit, Formate), danach Arbeitsfluss, Effekte und Restaurierung.
  Komponieren (Musik-Assistent, Notenblatt) und Spezialthemen (geringe Latenz braucht ein Audio-Interface zum
  Testen) folgen. Stimme wurde als geringere Priorität gewünscht; die KI-Gesangstrennung ist am aufwendigsten
  und kommt deshalb zuletzt.
- **Automatische Sicherung alle 2 Minuten in einen eigenen Ordner** (`%LOCALAPPDATA%\MusicWorker\Wiederherstellung`),
  nie über die Dateien des Nutzers. Grund: Ein automatisches Überschreiben könnte einen gewollten alten Stand
  zerstören. Jede laufende Sitzung hat einen eigenen Unterordner, damit sich zwei geöffnete MusicWorker-Fenster
  nicht in die Quere kommen. Geschrieben wird nur neues oder geändertes Audio, und die Beschreibung erst zum
  Schluss (erst Hilfsdatei, dann umbenennen) – so ist eine Sicherung nie halb fertig.
- **Nach einem Absturz genügt eine einzige Frage** („Wiederherstellen?“). Wiederhergestellte Arbeit gilt als
  ungespeichert; ein Mischpult-Projekt behält seinen ursprünglichen Speicherort, sodass Strg+S wie gewohnt dorthin
  speichert. Wer „Nein“ wählt, verwirft die Sicherung – sonst würde die Frage bei jedem Start wiederkommen.
- **Marker werden in WAV-Dateien als „cue“-Marker gespeichert** (Namen im üblichen „labl“-Format). Grund: Das ist
  der verbreitete Standard, den auch andere Audioprogramme lesen. MP3 kann keine Marker aufnehmen; im Mischpult
  stehen sie in der Projektdatei.
- **Marker wandern beim Schneiden mit:** Dahinterliegende rücken nach, Marker in einem gelöschten Bereich
  verschwinden, bei einer Tempoänderung wandern sie anteilig mit. Alle Marker-Änderungen sind rückgängig machbar
  und unterbrechen die Wiedergabe nicht – so kann man beim Anhören mit **M** Stellen markieren.
- **Tasten M und Bild↑/Bild↓:** „M“ für Marker ist in vielen Musikprogrammen üblich, Bild↑/↓ erinnert ans
  Kapitel-Springen. Im Noten-Reiter bleibt M ein Ton der Computer-Klaviatur.
- **Handbuch als PDF neben dem Programm, geöffnet mit dem PDF-Programm von Windows.** Grund: Funktioniert ohne
  Internet, lässt sich drucken, und MusicWorker braucht keinen eigenen PDF-Betrachter. Das Handbuch beschreibt
  noch den Stand 0.7; es wird in Sprint 9 einmal komplett auf den neuen Stand gebracht, statt nach jedem Sprint
  teilweise. Die neuen Tasten stehen schon in der Tastenkürzel-Übersicht.
- **Update-Prüfung höchstens einmal am Tag, nur ein Abruf der öffentlichen Release-Liste bei GitHub** – ohne
  persönliche Daten, abschaltbar. MusicWorker installiert nichts selbst, sondern bietet das Setup zum Herunterladen
  an. Grund: Du behältst die Kontrolle, und weil das Setup nicht signiert ist, soll Windows' Sicherheitsabfrage
  bewusst bestätigt werden.

### v0.9 – Lautheit & Export
- **Lautheit nach ITU-R BS.1770-4 / EBU R128** (K-Gewichtung, 400-ms-Blöcke, Gates bei -70 LUFS und -10 LU,
  Lautheitsumfang nach EBU Tech 3342, echte Spitze mit vierfacher Überabtastung). Grund: Genau so messen Spotify,
  YouTube, Apple und der Rundfunk. Zur Kontrolle habe ich die Messung mit dem Referenzwerkzeug ffmpeg verglichen –
  die Werte stimmen auf 0,1 LU überein.
- **Beim Normalisieren auf Lautheit begrenzt ein vorausschauender Begrenzer nur die Spitzen**, statt das Ziel zu
  verfehlen. Grund: Bei leisen, dynamischen Aufnahmen wäre -14 LUFS sonst oft nur mit Übersteuerung erreichbar.
  Wird stärker als 6 dB begrenzt, weist MusicWorker darauf hin, weil es dann gepresst klingen kann.
- **Ziele als Auswahlliste mit Klartext** („Spotify, YouTube (-14 LUFS)“) plus eigener Wert. Grund: Einsteiger
  kennen die Plattform, nicht die Zahl.
- **FLAC mit eigenem Kodierer und Dekodierer** (feste Prädiktoren, Rice-Kodierung, Stereo-Dekorrelation, MD5).
  Grund: Keine zusätzliche Bibliothek nötig, funktioniert auf jedem Windows. Geprüft mit dem offiziellen
  `flac`-Werkzeug (Prüfsummen korrekt, Dateigröße wie dessen Standardstufe); der Dekodierer liest auch Dateien
  anderer Programme bitgenau.
- **OGG Vorbis mit den freien Bibliotheken „.NET Ogg Vorbis Encoder“ und „NVorbis“ (MIT)**. Die Kodier-Bibliothek
  arbeitet nur in Stereo und in einem bestimmten Qualitätsbereich zuverlässig – deshalb wird immer in Stereo mit
  etwa 160 kbit/s gespeichert (sehr gute Qualität; Mono wird auf beide Kanäle verteilt). Außerdem verschluckt sie
  die ersten 1024 Samples; MusicWorker stellt deshalb genau so viel Stille voran, sodass die Datei exakt die
  richtige Länge und Lage hat. Andere Abtastraten als 44,1/48 kHz werden vorher umgerechnet.
- **M4A/AAC über den in Windows eingebauten Kodierer** (192 kbit/s). Grund: Bereits vorhanden, gute Qualität,
  keine Lizenzfragen.
- **Das zuletzt gewählte Exportformat wird gemerkt** – Editor und Mischpult teilen sich die Einstellung.
- **Einzelspuren sind immer gleich lang und beginnen beim Projektanfang.** Grund: So passen sie in jedem anderen
  Programm sofort zusammen. „Wie im Mix“ enthält Fader, Panorama, Effekte und den Hall-/Echo-Anteil der Spur, aber
  keine Master-Effekte – so ergeben alle Dateien zusammen wieder den Mix (per Test abgesichert, auch mit
  Auto-Absenkung). Stummgeschaltete Spuren werden übersprungen, weil sie bewusst nicht zum Stück gehören.
- **Ton aus Videos über Windows Media Foundation.** Grund: MP4/MOV/WMV kann Windows von Haus aus; für MKV gibt es
  einen Hinweis auf die kostenlose Erweiterung, falls Windows das Format nicht kennt.

### v0.10 – Mischpult-Komfort
- **Fade-Griffe als kleine weiße Quadrate oben an den Clip-Ecken**, die Kurve als abgedunkelte Fläche. Grund: So
  funktioniert es in den meisten Musikprogrammen; man sieht sofort, wie lang die Blende ist. Die Blende hat dieselbe
  Form wie die automatische Überblendung (gleiche Leistung), damit beides gleich klingt. Notenclips haben keine
  Griffe, weil ihr Klang am Ende bewusst ausklingt.
- **Klick ins Leere setzt weiterhin die Abspielposition, Ziehen ins Leere zieht einen Auswahlrahmen.** Grund: Die
  vertraute Bedienung bleibt, und der Rahmen braucht keine Zusatztaste.
- **Eingefügte Clips landen auf ihrer ursprünglichen Spur** (fehlt sie, auf der Spur mit derselben Nummer), Noten
  nur auf Notenspuren. Nach dem Einfügen steht die Abspielposition am Ende – so reiht mehrmaliges Strg+V Teile
  lückenlos aneinander (z. B. einen Refrain wiederholen).
- **Spurhöhe pro Spur plus ein Regler für alle.** Grund: Wichtige Spuren (z. B. Gesang) lassen sich groß anzeigen,
  der Rest bleibt kompakt. Höhe und Farbe werden im Projekt gespeichert, zählen aber nicht als „Änderung am Klang“.
- **Spuren werden durch Ziehen am Spurnamen umsortiert** (dazu „Nach oben/unten“ im Rechtsklick-Menü). Das
  Umsortieren ist rückgängig machbar; Auto-Absenkung und Gruppen bleiben an der richtigen Spur.

### v0.11 – Presets & neue Effekte
- **Zwei Arten von Presets: „Klang-Presets“ für alle Effekte auf einmal und Presets je Effekt.** Grund: Ein
  „Podcast-Klang“ besteht aus mehreren Effekten (Gate, EQ, Kompressor) – das soll ein einziger Klick sein. Wer nur
  den Hall wechseln will, nimmt das Menü am Hall. Ein Klang-Preset schaltet erst alle Effekte aus und stellt den
  EQ gerade; so klingt es immer gleich, egal was vorher eingestellt war.
- **Laden eines Effekt-Presets schaltet den Effekt ein.** Grund: Man will das Ergebnis sofort hören.
- **Eigene Presets liegen in `%APPDATA%\MusicWorker\presets.json`** und sind im Menü mit ★ markiert. Grund: Eine
  Datei lässt sich leicht sichern oder auf einen anderen Rechner mitnehmen; die fertigen Presets bleiben davon
  getrennt und können nicht versehentlich überschrieben werden.
- **Das Noise-Gate kommt ganz an den Anfang der Kette**, die Bandsättigung direkt hinter den EQ, Phaser, Tremolo
  und Stereo-Breite nach Chorus/Flanger und vor Echo/Hall. Grund: So arbeiten Studios üblicherweise – das Gate soll
  nur das Rauschen der Aufnahme sehen, nicht den Hall; Hall und Echo kommen zuletzt, damit sie natürlich ausklingen.
- **Stereo-Breite gleicht die Lautstärke aus**, wenn sie breiter macht. Grund: Sonst würde „breiter“ einfach
  „lauter“ bedeuten und man könnte den Klang nicht fair vergleichen.
- **Die Bandsättigung bleibt auch bei viel Drive unter 0 dB.** Leise Stellen werden etwas lauter, Spitzen weich
  abgerundet – das ist der gewünschte „dichtere“ Klang, ohne zu übersteuern.

### v0.12 – Restaurierung
- **Knackser werden über eine lineare Vorhersage gefunden** (das Modell „errät“ jedes Sample aus den vorherigen; wo
  es plötzlich weit daneben liegt, sitzt ein Knackser). Die Schwelle richtet sich nach der typischen Abweichung im
  jeweiligen Abschnitt – so werden leise und laute Passagen gleich behandelt. Grund: Ein fester Pegel-Schwellwert
  würde in lauten Stellen Musik und in leisen Stellen nichts erwischen.
- **Reparierte Stellen werden aus beiden Richtungen vorhergesagt und überblendet.** Grund: Nur von vorne
  vorhergesagt passt das Ende oft nicht zum Folgenden; aus beiden Richtungen entsteht ein nahtloser Übergang.
- **Spektrale Reparatur macht nur leiser, nie lauter.** Grund: Störungen sollen verschwinden, aber es sollen keine
  neuen Klänge entstehen. „Ersetzen“ nimmt den Klang von 0,3 s davor und danach als Vorbild, mit weichen Rändern in
  Zeit und Frequenz, damit keine Kanten hörbar sind.
- **Frequenzbereich per Strg+Ziehen im Spektrogramm.** Grund: Normales Ziehen markiert weiter nur die Zeit wie
  gewohnt; wer gezielt eine Störung „ausschneiden“ will, kann sie im Spektrogramm einrahmen.
- **Neues Menü „Reparieren“**, in das auch die Rauschentfernung umgezogen ist. Grund: Alles, was Aufnahmen
  rettet, ist an einer Stelle zu finden.

### v0.13 – Musik-Assistent
- **Tempo-Erkennung über eine „Einsatzkurve“ und Kammfilter.** MusicWorker misst, wo neue Klänge einsetzen
  (Bass-Bereich doppelt gewichtet, weil Bass-Trommel und Bass den Grundschlag tragen), und prüft für jedes Tempo
  zwischen 60 und 180 BPM, wie gut ein gleichmäßiges Raster auf diese Einsätze passt. Grund: Das ist robust und
  braucht keine Zusatzbibliothek.
- **Doppelt oder halb so schnell wird gezielt entschieden:** Liegt zwischen den Schlägen fast genauso viel wie auf
  ihnen, ist das schnellere Raster der eigentliche Grundschlag. Grund: Die häufigste Fehlerquelle bei der
  Tempo-Erkennung ist die Oktave (60 statt 120 BPM). Weil auch Menschen hier verschieden empfinden, bietet der
  Dialog im Mischpult zusätzlich „halb“ und „doppelt“ an.
- **Tonart nach Krumhansl-Schmuckler:** Die Verteilung der zwölf Tonstufen wird mit typischen Dur- und
  Moll-Profilen verglichen. Grund: bewährtes, nachvollziehbares Verfahren. Moll-Tonarten werden in deutscher
  Schreibweise klein geschrieben („a-Moll“, „Es-Dur“).
- **Tempowechsel gelten ab Taktanfängen** und werden in Ticks (musikalischer Zeit) gespeichert. Grund: Dann bleiben
  Noten, Raster und Metronom immer im Takt; Audioaufnahmen bleiben unverändert an ihrer Stelle (sie werden
  durch einen Tempowechsel nicht gedehnt). Ein Notenclip, der verschoben wird, wird bei Tempowechseln neu
  berechnet, weil seine Noten dann in einem anderen Tempo liegen können.
- **Akkordfolgen werden „eng geführt“:** Für jeden Akkord wird die Umkehrung gewählt, die am nächsten am vorigen
  liegt. Grund: So klingt eine Begleitung wie von einem Pianisten gespielt statt in großen Sprüngen.
- **Arpeggiator und Akkorde verändern echte Noten** (kein Live-Effekt). Grund: Das Ergebnis ist sofort im
  Noten-Editor sichtbar, lässt sich weiter bearbeiten, als MIDI exportieren und mit Strg+Z zurücknehmen.
- **Schlagzeug-Raster als eigenes Fenster** mit 16 Sechzehnteln pro 4/4-Takt (bei anderen Taktarten passend mehr
  oder weniger Spalten). Grund: Ein Klick-Raster ist für Rhythmen viel schneller als einzelne Noten zu zeichnen;
  die Schläge werden als General-MIDI-Schlagzeugnoten eingefügt und sind danach normale Noten.

### v0.14 – Notenblatt & Aufnahme mit geringer Latenz
- **Das Notenblatt wird selbst gezeichnet** (Linien, Notenköpfe, Schlüssel und Vorzeichen als Formen) statt mit einer
  Notensatz-Schriftart. Grund: Es soll auf jedem Windows-PC gleich aussehen, ohne dass eine besondere Schrift
  installiert sein muss. Die Zeichenlogik liegt im Kern und kann WPF (Bildschirm, Drucker) und SVG (Tests,
  Vorschau) bedienen – so ließ sich das Notenbild während der Entwicklung auch ohne Windows prüfen.
- **Bewusst einfache Notation:** Zeiten werden auf Sechzehntel gerundet, gleichzeitig beginnende Noten werden zum
  Akkord, Noten über Taktstriche bekommen Haltebögen, Synkopen werden am Schlag geteilt. Grund: Das Notenblatt
  soll gut lesbar sein; eingespielte Noten sind nie ganz exakt. Triolen und mehrere unabhängige Stimmen in einem
  System werden (noch) nicht dargestellt.
- **Klaviersystem automatisch:** Liegt eine Spur sowohl hoch als auch tief, wird sie auf Violin- und Bassschlüssel
  verteilt (Trennung beim eingestrichenen C). Grund: So sehen Klavierstimmen aus wie in gedruckten Noten.
- **PDF direkt aus MusicWorker** (jede Seite als scharfes Bild mit 300 dpi). Grund: Nicht jeder Rechner hat einen
  PDF-Drucker, und so braucht es keine Zusatzbibliothek. Drucken geht über den normalen Windows-Druckdialog.
- **Tonart des Notenblatts:** Wurde im Projekt eine Tonart erkannt, wird sie genommen, sonst wird sie aus den Noten
  bestimmt (bei Dur/paralleler Moll-Tonart entscheidet der erste Akkord). Sie lässt sich im Fenster ändern.
- **Treiberwahl mit Rückfall:** ASIO → WASAPI → Standard. Grund: Treiber verhalten sich je nach Gerät sehr
  unterschiedlich; MusicWorker soll niemals stumm bleiben, sondern dann eben mit etwas mehr Verzögerung spielen
  und das in der Statuszeile sagen.
- **Mithören über den Fader der scharfgeschalteten Spur.** Grund: Kein zusätzlicher Regler nötig, und man hört sich
  so laut, wie die Spur später auch klingt. Damit man auch ohne laufende Wiedergabe mithören kann, öffnet
  MusicWorker dafür einen eigenen leisen Ausgang, der beim Abspielen automatisch wieder freigegeben wird
  (ASIO und WASAPI exklusiv erlauben nur einen Ausgang).
- **Geräte mit anderer Abtastrate** (z. B. Mikrofon mit 48 kHz in einem 44,1-kHz-Projekt) werden beim Aufnehmen
  hochwertig umgerechnet (gefensterte Sinc-Interpolation). Grund: Im geteilten WASAPI-Modus liefert Windows das
  Format des Geräts, nicht das des Projekts.

### v0.15 – Stimme & KI
- **De-Esser vergleicht die Höhen mit dem ganzen Signal** statt mit einem festen Pegel. Grund: So erkennt er
  Zischlaute bei leisen wie lauten Aufnahmen gleich zuverlässig. Abgesenkt wird, indem zu einer
  tiefpassgefilterten Fassung übergeblendet wird – ohne Zischlaut bleibt die Aufnahme bit-genau unverändert.
- **Formanterhalt über die spektrale Hülle:** Erst wird die Tonhöhe wie bisher verschoben (dabei wandert die
  Klangfarbe mit), danach wird in jedem kurzen Abschnitt die Hülle des Originals wiederhergestellt. Grund: Die
  verschobene Hülle ist genau die gestreckte Original-Hülle – sie muss also nur aus dem Original geschätzt werden,
  was robuster ist als eine Schätzung aus der veränderten Stimme. Funktioniert für Stimmen bis etwa 400 Hz
  Grundton (also praktisch alle Sing- und Sprechstimmen außer sehr hohem Sopran).
- **KI-Trennung mit „Spleeter“** (Deezer, MIT-Lizenz) über die Bibliothek sherpa-onnx (Apache-2.0). Grund:
  freie Lizenz, gute Qualität bei Gesang/Begleitung, kleines Modell (35 MB) und schnell (ein 4-Minuten-Song in
  etwa 20 – 60 Sekunden auf einem normalen PC). Die Trennung wurde während der Entwicklung mit dem echten Modell
  geprüft: Wo nur Begleitung spielt, bleibt die Gesangsspur still, und die Pegel beider Teile stimmen mit dem
  Original überein.
- **Modell erst bei Bedarf herunterladen** (nach Nachfrage, mit Fortschritt in der Statuszeile), gespeichert unter
  `%LOCALAPPDATA%\MusicWorker\models`. Grund: Das Setup bleibt klein, und wer die KI nie nutzt, lädt nichts.
  Die Musik selbst verlässt den Rechner nie.
- **Lange Songs werden in 30-Sekunden-Abschnitten** mit je einer Sekunde Kontext getrennt und weich überblendet.
  Grund: geringer Speicherbedarf, ohne hörbare Nahtstellen. Etwas Stille vor jedem Abschnitt verhindert einen
  Knackser am Anfang.
- **Im Mischpult wird das Original stummgeschaltet, nicht gelöscht.** Grund: Man kann jederzeit vergleichen oder
  zurück – und mit Strg+Z ist alles wieder wie vorher.

### v1.0 – Feinschliff
- **Handbuch um neun Kapitel erweitert** (Sicherheit & Marker, Lautheit & Export, Mischpult-Komfort, Presets &
  Effekte, Reparieren, Musik-Assistent, Notenblatt, geringe Latenz, Stimme & KI) plus ein viertes
  Schritt-für-Schritt-Projekt (Karaoke-Version), neue Tastenkürzel, Tipps und 22 neue Lexikon-Begriffe.
  Grund: Das Handbuch soll weiterhin alles für Einsteiger erklären; alle Menünamen wurden mit der App abgeglichen.
- **Gesamttest vor 1.0:** alle Kern-Tests, der Prüfstand für die ViewModels (inklusive echter KI-Trennung mit dem
  Original-Modell) und der Kompilier-Check der Oberfläche. Grund: Die Version 1.0 soll als Ganzes stimmig sein.
- **Gestaltung der Oberfläche bewusst noch nicht verändert.** Grund: Das Aussehen übernimmt der Auftraggeber
  zum Schluss.

### v1.1 – Dunkles Design
- **Eigene Vorlagen statt eines fertigen Themes.** Als das dunkle Design entstand, lief MusicWorker noch auf
  .NET 8, das für WPF kein dunkles Design mitbringt; das „Fluent“-Design neuerer Versionen hätte zudem das Aussehen
  aller Bedienelemente verändert. Grund: Das helle Design soll genau so bleiben, wie es ist; eigene, schlichte Vorlagen für Knöpfe, Menüs, Listen, Felder, Schieberegler, Bildlaufleisten,
  Rahmen und Reiter geben volle Kontrolle über jede Farbe.
- **Hell bleibt die unveränderte Windows-Optik.** Das helle Design enthält nur die Farben, die MusicWorker selbst
  festlegt; alle Bedienelemente sehen aus wie bisher. Grund: Wer nichts umstellt, merkt keinen Unterschied.
- **Umschalten ohne Neustart** über austauschbare Ressourcen-Wörterbücher (Themes/Light.xaml, Themes/Dark.xaml);
  offene Fenster und Dialoge wechseln sofort, auch die Titelleiste wird dunkel. „Wie Windows“ folgt dem App-Modus
  von Windows, auch wenn er sich während des Betriebs ändert.
- **Akzentfarben im Dunklen heller** (z. B. L blau, R rosa, Effektregler). Grund: Die kräftigen Töne des hellen
  Designs wären auf dunkelgrauem Grund schlecht lesbar. Die großen Zeichenflächen (Wellenform, Spuren, Piano-Roll,
  Spektrum) waren schon immer dunkel und bleiben gleich.

### v1.2 – Umstellung auf .NET 10
- **Von .NET 8 auf .NET 10 (LTS).** Grund: Microsoft hat die Unterstützung für .NET 8 am 10. November 2026
  beendet; .NET 10 ist die aktuelle Version mit Langzeit-Unterstützung (bis November 2028) und erhält weiter
  Sicherheitsupdates. Für Nutzer ändert sich nichts: Das Setup bringt die Laufzeit wie bisher mit, es muss
  nichts zusätzlich installiert werden.
- **Bibliotheken unverändert.** Alle verwendeten Pakete laufen auch unter .NET 10. Grund: kleinstmöglicher
  Umstieg, nur die Zielplattform wechselt.

### v1.3 – Aufnahmen abgleichen
- **Abgleich im Mischpult, Einstieg auch im Editor-Menü *Datei*.** Grund: Der Editor zeigt immer genau eine
  Datei; mehrere Aufnahmen übereinander zu sehen und anzuhören geht nur mit Spuren. Der Menüpunkt *Datei →
  Mehrere Aufnahmen abgleichen …* führt deshalb direkt ins Mischpult.
- **Zweistufiger Abgleich: grob über Einsätze, fein über die Wellenform (GCC-PHAT).** Grund: Der Vergleich der
  Toneinsätze im 10-ms-Raster ist auch bei stundenlangen Aufnahmen schnell und unempfindlich gegen Lautstärke und
  Klangfarbe; die Feinsuche vergleicht dann nur noch die Phase der Wellenform und trifft so auf ein Sample genau,
  auch wenn Mikrofone und Räume verschieden klingen. Die drei besten Grob-Kandidaten werden fein geprüft, damit
  sich wiederholende Takte nicht zu einem Versatz um einen Takt führen.
- **Drift messen statt nur verschieben.** Grund: Zwei Geräte laufen nie exakt gleich schnell (oft 20 – 100
  Millionstel). Bei einer Stunde sind das bis zu 0,4 s – hörbar als Echo. Bei mindestens 40 s Überlappung wird
  der Versatz am Anfang und Ende gemessen und die Aufnahme minimal in der Geschwindigkeit angepasst. Kleinere
  Abweichungen (unter 5 ppm) werden ignoriert.
- **Unsichere Treffer werden nicht angewendet.** Grund: Lieber eine Spur liegen lassen und darauf hinweisen, als
  sie an eine falsche Stelle zu schieben. Die Sicherheit misst, wie weit der Treffer über zufälligen
  Übereinstimmungen liegt.
- **Ganze Spuren verschieben.** Grund: Liegen auf einer Spur mehrere Clips, bleiben ihre Abstände erhalten.
  Liegt eine Aufnahme vor der Referenz, rutscht alles gemeinsam nach rechts, statt Audio abzuschneiden.

### v1.4 – Gruppen-Equalizer
- **Equalizer an der Gruppe statt Mehrfachauswahl von Spuren.** Grund: Gruppen gibt es schon (gemeinsamer Fader
  und Mute); der Equalizer passt genau dorthin, bleibt im Projekt gespeichert und lässt sich jederzeit wieder
  öffnen. Eine Mehrfachauswahl müsste man jedes Mal neu treffen.
- **Der volle 15-Band-Equalizer wie im Editor**, mit denselben Voreinstellungen. Grund: dieselbe Bedienung an
  beiden Stellen; der kleine 3-Band-EQ im Kanalzug jeder Spur bleibt für die Feinabstimmung einzelner Spuren und
  wirkt zusätzlich.
- **Eigenes Fenster, nicht modal.** Grund: Während der Equalizer offen ist, kann man abspielen, anhalten und
  zuhören – Klang einstellen geht nur mit den Ohren.
- **Technisch wirkt der Gruppen-EQ auf jede Spur der Gruppe** (nach ihren eigenen Effekten). Grund: Ein Equalizer
  ist linear, deshalb klingt das genau so wie die entzerrte Summe; zugleich gehen Hall- und Echo-Sends sowie der
  Export von Einzelspuren automatisch mit dem Gruppen-Klang.
- **Rückgängig fasst eine Reglerbewegung zusammen.** Grund: Beim Ziehen entstehen viele kleine Änderungen; ein
  Strg+Z soll die ganze Bewegung zurücknehmen, nicht ein Zehntel-dB.
- **Abgleichen legt automatisch die Gruppe „Aufnahmen“ an.** Grund: Wer mehrere Aufnahmen abgleicht, will sie
  danach fast immer gemeinsam bearbeiten.

### v1.4.1 – Equalizer neben den Effekten (auf Wunsch)
- **Der Equalizer steht im Editor rechts neben den Effektfeldern statt darunter.** Grund: Auf breiten Bildschirmen
  ist rechts Platz frei, während der Equalizer unten abgeschnitten wurde und erst nach Scrollen ganz sichtbar war.
  Jetzt sind Effekte und alle 15 Regler gleichzeitig zu sehen. Die Effektfelder brechen im verbleibenden Platz
  in weitere Reihen um; die Entscheidung aus v0.7.1 (gleich hohe Felder, Regler auf einer Linie) gilt weiter.

### v1.5 – Einfügen aus anderen Aufnahmen
- **Einfügen und mischen statt mehrerer Spuren im Editor.** Grund: Der Editor bleibt bewusst „eine Datei“ –
  übersichtlich und genau. Wer einen Ausschnitt *über* die Aufnahme legen will (Applaus, zweite Stimme), bekommt
  dafür *Einfügen und mischen* (Strg+Umschalt+V); wer mehrere Spuren getrennt regeln will, schickt den Ausschnitt
  mit einem Klick als neue Spur ins Mischpult.
- **Andere Formate werden beim Einfügen angepasst statt abgelehnt.** Grund: Bisher ging Einfügen nur bei gleicher
  Abtastrate und Kanalzahl – genau beim Zusammensetzen aus verschiedenen Aufnahmen (Handy 48 kHz Mono, Rekorder
  44,1 kHz Stereo) scheiterte es dann. Stereo wird für Mono-Dateien gemittelt, Mono für Stereo auf beide Kanäle
  gelegt; die Statuszeile weist auf die Umrechnung hin.
- **Eine gemeinsame Zwischenablage für Editor und Mischpult.** Grund: Ausgeschnittene Bereiche anderer Spuren sollen
  dort ankommen, wo man weiterarbeitet. Im Mischpult kopierte Clips landen als zusammengefügtes Audio (so wie sie
  klingen, ohne Fader und Effekte) auch in der Zwischenablage des Editors.
- **Beim Mischen wird nicht automatisch leiser gemacht.** Grund: Eine heimliche Pegeländerung würde die vorhandene
  Aufnahme verfälschen. Wird die Summe zu laut, warnt die Statuszeile mit dem Spitzenpegel.

### v1.6 – Instrumente getrennt regeln
- **Ohne KI: harmonisch-perkussive Trennung mit Medianfiltern (FitzGerald 2010) plus Frequenzweiche.** Grund:
  Gewünscht war eine Lösung ohne KI-Anbindung. Im Spektrogramm sind Schläge senkrechte Linien (kurz, über alle
  Frequenzen), gehaltene Töne waagrechte (lang, auf einer Frequenz) – zwei Medianfilter trennen beides. Der gehaltene
  Anteil wird an der Bass-Grenze (Standard 180 Hz, einstellbar) in Bass und Rest geteilt. Kein Download, kein Modell,
  funktioniert offline auf jedem Rechner.
- **Drei Anteile statt „Gitarre“ einzeln.** Grund: Ohne KI lassen sich Gitarre, Keyboard und Gesang nicht sicher
  auseinanderhalten – sie klingen alle gehalten und liegen im selben Frequenzbereich. Ehrlich benannt heißt der dritte
  Anteil deshalb „Gitarren & Rest“. Wer den Gesang zusätzlich herausnehmen will, kombiniert mit der KI-Gesangstrennung.
- **Weiche Masken, die sich zu 1 summieren.** Grund: Bei 0 dB auf allen Reglern bleibt die Aufnahme bitgenau gleich,
  und die drei Mischpult-Spuren ergeben zusammen exakt das Original. Weiche statt harter Masken vermeiden das
  „Blubbern“ (musikalisches Rauschen) harter Trennungen, dafür klingen ausgeschaltete Anteile leise durch.
- **Masken aus der Kanalsumme, für alle Kanäle gleich.** Grund: Getrennt berechnete Masken je Kanal ließen das
  Stereobild wackeln.
- **Zwei Wege: direkt anwenden oder drei Spuren ins Mischpult.** Grund: Die Trennung dauert etwa 7 – 8 Sekunden pro
  Minute Musik. Fürs Ausprobieren ist das Mischpult besser – einmal trennen, dann mit den Fadern live regeln.

### v1.7 – Üben
- **Übungsmodus live statt als Effekt.** Grund: Beim Üben will man Tempo und Tonart ausprobieren, ohne jedes Mal
  zu rechnen oder die Datei zu verändern. Die Zeitdehnung (WSOLA, wie bei *Tempo & Tonhöhe*) läuft deshalb
  Stück für Stück direkt in der Wiedergabe; Tonhöhe = zusätzlich gestreckt und neu abgetastet. Ein Wechsel startet
  die Wiedergabe an derselben Stelle neu – so bleibt die Positionsanzeige exakt.
- **Tempo-Schritte von 5 %, Ton in Halbtönen.** Grund: Typische Übungsschritte (75 %, 80 %, 90 % …); feinere Werte
  sind im Dialog einstellbar. Halbtöne passen zu umgestimmten Instrumenten (z. B. -1 für „Eb-Stimmung“).
- **Akkorde ohne KI: Chroma + Dreiklang-Schablonen + Viterbi-Glättung.** Grund: Funktioniert offline und schnell;
  die Glättung verhindert flackernde Wechsel. Erkannt werden nur Dur und Moll – Septakkorde und Spezialakkorde
  würden die Fehlerquote deutlich erhöhen. Die Namen folgen deutschen Liederbüchern (B = Bb, H = B).
- **Akkorde verschwinden nach einer Bearbeitung.** Grund: Nach einem Schnitt stimmen die Positionen nicht mehr –
  lieber neu erkennen als falsche Akkorde anzeigen. Das Taktraster bleibt (das Tempo ändert sich nicht).
- **Taktraster aus der Tempo-Erkennung, von Hand korrigierbar.** Grund: Die Erkennung trifft das Tempo meist, die
  „1“ aber nicht immer – deshalb lassen sich Verschiebung und Taktanfang einstellen.

### v1.8 – Schneiden
- **Überblendung statt Nulldurchgang-Suche.** Grund: Das Einrasten auf Nulldurchgänge verschiebt die Auswahl
  unbemerkt und hilft bei Stereo nicht (links und rechts kreuzen die Null an verschiedenen Stellen). Eine 4-ms-
  Überblendung zwischen „davor“ und „danach“ entfernt das Knacken zuverlässig und ist nicht hörbar.
- **Gleiche Länge wie beim harten Schnitt.** Grund: Wer sample-genau schneidet (z. B. im Takt), soll exakt die
  erwartete Länge bekommen. Die Überblendung nutzt deshalb Audio, das ohnehin um die Naht herum liegt.
- **Knackfreie Schnitte standardmäßig an, aber abschaltbar.** Grund: Für fast alle Fälle besser; wer bewusst
  harte Schnitte braucht (Sounddesign, Tests), schaltet sie im Menü *Bearbeiten* aus.
- **Pausen kürzen statt löschen.** Grund: Ganz entfernte Pausen klingen gehetzt. Anfang und Ende jeder Pause bleiben
  stehen (Atem, Ausklang), nur die Mitte fällt weg.
- **Aufteilen an Markern, Dateiname aus dem Markernamen.** Grund: Marker gibt es schon (Taste M, umbenennen per
  Doppelklick); so wird aus einem Konzertmitschnitt mit einem Klick eine nummerierte Stückliste.

### v1.9 – Reparieren
- **Spektraler Radierer = vorhandene spektrale Reparatur ohne Dialog.** Grund: Die Technik gab es seit v0.12 schon
  (*Störgeräusch entfernen*), sie war nur umständlich zu erreichen. Umschalt+Entf ersetzt die Markierung sofort –
  Strg+Z holt sie zurück. Ein zweites Verfahren hätte nur verwirrt.
- **Declipper erkennt „flache“ Spitzen, nicht nur laute.** Grund: Auch saubere Aufnahmen erreichen ihren Höchstwert;
  abgeschnitten ist eine Stelle erst, wenn mehrere Samples nahezu gleich am Anschlag kleben. So bleiben saubere
  Dateien unverändert.
- **Nachbildung mit Hermite-Kurve statt LPC.** Grund: Die Kurve setzt Wert und Steigung an beiden Rändern fort – das
  ergibt eine natürliche Wellenspitze und ist schnell. Im Test sinkt der Fehler zum Original auf weniger als die Hälfte.
- **Nach dem Reparieren leiser machen (abschaltbar).** Grund: Die nachgebildeten Spitzen sind höher als die alte
  Grenze; ohne Leisermachen würden sie beim Speichern wieder abgeschnitten.
- **Brumm-Entferner mit schmalen Kerbfiltern, vorwärts und rückwärts.** Grund: Ein breiter Hochpass würde Bass und
  Grundtöne mitnehmen. Kerbfilter (≈ 2,5 Hz breit je Oberton) treffen nur das Brummen; die doppelte Anwendung hebt die
  Phasenverschiebung auf.
- **Netzfrequenz automatisch erkennen.** Grund: Wer eine fremde Aufnahme repariert, weiß oft nicht, ob sie aus einem
  50- oder 60-Hz-Land stammt. Verglichen wird, wie stark sich 50/100/150 Hz bzw. 60/120/180 Hz aus ihrer Umgebung abheben.

### v1.10 – Komfort
- **Stapelverarbeitung mit fester, kurzer Kette.** Grund: Die häufigsten Aufgaben bei vielen Dateien sind immer dieselben
  (Stille weg, gleich laut, Ausblenden, umwandeln). Eine frei zusammenstellbare Effektkette wäre mächtiger, aber für
  Gelegenheitsnutzer schwer zu bedienen. Die Originale werden nie überschrieben – gleicher Name im Zielordner,
  sonst „(bearbeitet)“.
- **Fehler einzeln melden statt abbrechen.** Grund: Bei 50 Dateien soll eine kaputte nicht die anderen 49 aufhalten.
- **Tags selbst schreiben statt einer weiteren Bibliothek.** Grund: ID3v2.3, Vorbis-Kommentare und LIST/INFO sind
  einfache Formate; so bleibt das Setup klein und es gibt keine neue Lizenz. ID3v2.3 statt 2.4, weil Windows und ältere
  Autoradios 2.4 oft nicht lesen.
- **Vorbis-Kommentare in OGG selbst bauen.** Grund: Der OGG-Kodierer speichert Umlaute als Latin-1 statt UTF-8 –
  „Ämter“ würde in Playern falsch angezeigt.
- **Kein Cover in WAV, keine Tags in M4A.** Grund: WAV hat keinen verbreiteten Platz für Bilder; MP4-Atome nachträglich zu
  ändern ist aufwendig und fehleranfällig. Wer Tags braucht, nimmt MP3, FLAC oder OGG – das steht im Dialog.
- **Referenz-Vergleich gleicht nur die Balance an, nicht die Lautstärke.** Grund: Lauter klingt fast immer „besser“.
  Der Gesamtpegel wird herausgerechnet (Median über alle Bänder); die Lautheit zeigt der Vergleich getrennt an.
- **Vorschlag geglättet, auf ±6 dB begrenzt und nur zu 70 %.** Grund: Ein Stück soll der Referenz ähnlicher werden,
  nicht eine Kopie ihres Klangs; schmale, starke Korrekturen klingen künstlich.
- **A/B gleich laut und an derselben Stelle.** Grund: Nur so hört man wirklich den Klangunterschied. Die Referenz wird
  dafür auf die Lautheit der eigenen Aufnahme gebracht; der Live-EQ wirkt dabei nicht auf die Referenz.

### v1.11 – Üben & Verstehen
- **Tempo-Trainer erkennt den Schleifen-Rücksprung in der Abspielanzeige.** Grund: So bleibt die Wiedergabe unverändert;
  der Trainer setzt nur das Übungstempo neu, wofür es schon den nahtlosen Neustart an derselben Stelle gibt.
- **Songteile über Klangmuster und Lautstärke statt über KI.** Grund: Wiederholte Teile haben dieselben Akkorde; der
  Refrain ist meist der lauteste wiederholte Teil. Grenzen entstehen, wo sich die letzten 6 Sekunden deutlich von den
  nächsten 6 unterscheiden; Teile sind mindestens 8 Sekunden lang. Ein Muster nur am Anfang und Ende gilt als Intro/Outro.
- **Ergebnis als Marker.** Grund: Marker kann man schon verschieben, umbenennen, anspringen und zum Aufteilen nutzen –
  falsch erkannte Teile korrigiert man mit zwei Klicks.
- **Melodie nur einstimmig.** Grund: Die vorhandene Tonhöhenerkennung (YIN) findet einen Ton zur Zeit; für Akkorde wäre
  eine ganz andere, deutlich unsicherere Technik nötig. Ein Median über 50 ms glättet Ausreißer, Abschnitte unter 70 ms
  gelten als Gleiten.
- **Liedtext hängt an Markern.** Grund: Marker bleiben in WAV-Dateien gespeichert und lassen sich beim Abspielen mit M
  im Takt setzen – kein eigenes Dateiformat nötig.

### v1.12 – Klang & Bedienung
- **Mastering als feste Kette statt als „intelligente“ Analyse.** Grund: Kompressor und Lautheit gibt es schon und sie
  sind getestet; drei Stile decken die häufigen Wünsche ab. Vor dem Kompressor wird auf -16 LUFS vorgepegelt, damit die
  Schwelle bei leisen und lauten Mischungen gleich wirkt.
- **Atemgeräusche über Pegel und Rauschanteil.** Grund: Atem ist leiser als Gesang und rauschiger (viele Nulldurchgänge);
  nur Stellen von 80 ms bis 1,2 s gelten als Atem, damit Pausen und Zischlaute unberührt bleiben. Absenken statt
  Löschen klingt natürlicher.
- **Vorher/Nachher spielt die geöffnete Datei, gleich laut.** Grund: Lauter klingt immer „besser“; ohne Angleichung wäre
  der Vergleich wertlos. Es wird nur die Wiedergabe umgeschaltet, nichts wird verändert.
- **Verlauf springt über Rückgängig/Wiederholen.** Grund: Kein zweites Speichermodell nötig; jeder Stand bleibt erreichbar.
- **Eigene Kürzel nur mit Strg/Alt oder F-Tasten.** Grund: Einzelne Buchstaben würden das Tippen in Textfeldern stören.
- **Stapel-Vorlagen als eigener erster Schritt.** Grund: Der bisherige Dialog bleibt gleich; die Vorlage füllt ihn nur vor.

## Verwendete Bibliotheken

- [NAudio](https://github.com/naudio/NAudio): Audio-Ein-/Ausgabe und Dateiformate (MIT-Lizenz)
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet): MVVM-Grundbausteine (MIT-Lizenz)
- [MeltySynth](https://github.com/sinshu/meltysynth): SoundFont-Synthesizer in reinem C# (MIT-Lizenz)
- [.NET Ogg Vorbis Encoder](https://github.com/SteveLillis/.NET-Ogg-Vorbis-Encoder): OGG-Vorbis-Kodierer (MIT-Lizenz)
- [NVorbis](https://github.com/NVorbis/NVorbis): OGG-Vorbis-Dekodierer (MIT-Lizenz)
- [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx): führt das KI-Modell zur Gesangstrennung aus (Apache-2.0-Lizenz; enthält ONNX Runtime, MIT-Lizenz)
- [SharpZipLib](https://github.com/icsharpcode/SharpZipLib): Entpacken des KI-Modells (MIT-Lizenz)
- KI-Modell [Spleeter](https://github.com/deezer/spleeter) (2 Stems) von Deezer: Gesang/Begleitung (MIT-Lizenz; wird erst bei Bedarf heruntergeladen)
