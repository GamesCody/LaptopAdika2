VAR quest_started = false
VAR quest_completed = false

-> start

=== start ===
# speaker: npc
Mam dla Ciebie sprawę. Potrzebuję pomocy i tylko Ty możesz to ogarnąć.

+ [Jasne, pomogę.]
    # speaker: npc
    Świetnie. Znajdź dla mnie zaginiony notatnik i wróć, gdy będziesz go mieć.
    ~ quest_started = true
    -> END

+ [Nie teraz.]
    # speaker: npc
    Rozumiem. Wróć, kiedy będziesz gotowy.
    -> END
