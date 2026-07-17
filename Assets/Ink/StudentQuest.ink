VAR Report = false
VAR greeted3 = false
VAR taskCompleted3 = false
VAR allTasksDone = false
VAR Fight = false

-> start

=== start ===
{ taskCompleted3:
    # speaker: profesor
    Swietnie sie spisales z tym raportem. Dobrze Cie widziec!

    { allTasksDone:
        # speaker: profesor
        Widze, ze nie tylko mnie pomogles!
        # speaker: profesor
        Chcialbys moze poprawke?
        + [Pewnie]
            -> walka
        + [Pozniej]
            -> refuse
    }

    -> END
- else:
    { greeted3 == false:
        ~ greeted3 = true
        # speaker: profesor
        Witaj! Potrzebuje twojej pomocy.
        # speaker: profesor
        Czy mozesz dostarczyc ten raport do gabinetu dyrektora?

        + [Juz mam raport]
            ~ Report = true
            -> check
        + [Jasne, wezme go]
            -> check

    - else:
        -> check
    }
}

=== check ===
{ Report:
    # speaker: profesor
    Wspaniale! Raport dostarczony! Dziekuje Ci bardzo za pomoc.
    ~ taskCompleted3 = true

    { allTasksDone:
        # speaker: profesor
        Widze, ze nie tylko mnie pomogles!
        # speaker: profesor
        Chcialbys moze poprawke?
        + [Pewnie]
            -> walka
        + [Pozniej]
            -> refuse
    }

    -> END
- else:
    # speaker: profesor
    Czy dostarczyles raport dyrektorowi?

    + [Zaraz go zaniose]
        -> accept
    + [Nie dam rady teraz]
        -> refuse
}

=== walka ===
# speaker: narrator
Szykuj sie!
# bossFightTriggered
~ Fight = true
-> END

=== accept ===
# speaker: profesor
Idealnie! Dziekuje za Twoj czas i chec pomocy.
-> END

=== refuse ===
# speaker: profesor
Rozumiem, zaden problem. Wroc, kiedy bedziesz mogl lub mogla.
-> END
