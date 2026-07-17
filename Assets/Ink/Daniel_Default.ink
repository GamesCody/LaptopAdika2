VAR czy_zna_plan = false
VAR liczba_swiec = 0
VAR daniel_should_move = false

-> start

=== start ===
{ czy_zna_plan == false:
    # speaker: Daniel
    Chyba cos sie wysypalo, bo jeszcze nie ustalilismy planu. Pogadaj z nami jeszcze raz za chwile.
    -> END
- else:
    { liczba_swiec < 5:
        # speaker: Daniel
        Znajdz wszystkie swiece, potrzebujemy ich! Mamy ich obecnie {liczba_swiec}/5.
        # enableDanielCandles
    - else:
        # speaker: Daniel
        Masz wszystkie piec? Idealnie... Czas zaczac rytual kompilacji!
        ~ daniel_should_move = true
    }
}

-> END
