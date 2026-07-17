VAR laptopReturned = false
VAR maciekWait = false
VAR koniecQuestMacka = false 

// --- GŁÓWNY PRZEPŁYW ---
-> main

=== main ===
{ laptopReturned:
    -> scena_dziekuje_za_pomoc
- else:
    -> scena_1_konfrontacja
}

// --- WĘZŁY FABULARNE ---

=== scena_dziekuje_za_pomoc ===
{ koniecQuestMacka:
    // Kwestia wypowiadana po zakończeniu questa
    ahhh... zapaliłbym coś.
    # speaker: maciek
    -> END
- else:
    // Scena podziękowania (odpala się tylko raz)
    ~ koniecQuestMacka = true
    # speaker: narrator
    Maciek widzi Cię i uśmiecha się.

    # speaker: maciek
    Hej! Dziękuję Ci naprawdę za pomoc!

    # speaker: maciek
    Udało mi się przepisać cały kod na Linuxa. Profesor będzie z siebie zadowolony.

    # speaker: maciek
    Bez Ciebie nigdy bym tego nie zrobił. Jesteś legendą!

    # speaker: maciek
    Czekaj… może Ci się jeszcze do czegoś przydać?
    -> END
}

=== scena_1_konfrontacja ===
{ maciekWait:
    -> sprawdz_laptop
- else:
    # speaker: narrator
    Gracz wchodzi do klasy i jest świadkiem następującej wymiany zdań.

    # speaker: maciek
    Proszę pana profesora, zrobiłem program.
    # speaker: profesor
    Doskonale, doskonale... proszę mi pokazać... a co to jest?

    # speaker: maciek
    Program, program potrafi...

    # speaker: profesor
    Nie pytam o to! Co to za system?!

    Eeee...
    # speaker: maciek

    # speaker: profesor
    CO TO ZA SYSTEM?!

    # speaker: maciek
    W-windows... Windows, proszę pana.

    # speaker: profesor
    Jaki Windows?! JAKI WINDOWS?! TY GŁUPCZE!

    # speaker: profesor
    Tylko Linux!

    # speaker: profesor
    Ile razy mam powtarzać?!

    # speaker: maciek
    Ale panie profesorze, to tylko... system.

    # speaker: profesor
    Agh... augh!

    # speaker: narrator
    (łapie się za pierś)

    # speaker: profesor
    Moje serce... moje serce!

    # speaker: profesor
    CO TY POWIEDZIAŁEŚ?!

    # speaker: maciek
    T-to tylko sys...

    # speaker: profesor
    NIE!

    # speaker: profesor
    Zamilcz!

    # speaker: maciek
    Ale profesorze...

    # speaker: profesor
    Jaki „profesorze"?!

    # speaker: profesor
    Ja już...

    # speaker: profesor
    Ja już nie mam ucznia.

    # speaker: profesor
    ODEJDŹ!!!

    # speaker: profesor
    Odejdź...

    # speaker: maciek
    Stary… on zaraz zejdzie na zawał, a ja wylecę ze szkoły.

    # speaker: maciek
    Ten kod to moje życie, ale on nie tknie niczego, co nie jest napisane pod Linuxem.

    # speaker: maciek
    Pomożesz mi?

    # speaker: maciek
    Trzeba przepisać biblioteki, zmienić ścieżki i skompilować to na jego ulubionej dystrybucji…

    # speaker: maciek
    Zanim on wezwie karetkę albo komisję dyscyplinarną.
    ~ maciekWait = true
    -> END
}

=== sprawdz_laptop ===
{ laptopReturned:
    -> scena_dziekuje_za_pomoc
- else:
    # speaker: narrator
    Maciek nerwowo zerka na zegarek.

    # speaker: maciek
    Pośpiesz się z tym laptopem!
    
    -> END 
}