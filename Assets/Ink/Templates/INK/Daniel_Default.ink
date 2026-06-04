VAR czy_zna_plan = false
VAR liczba_swiec = 0
VAR daniel_should_move = false
VAR daniel_ritual_stage = 0
VAR daniel_ritual_intro_seen = false
VAR daniel_candle_slot_1 = false
VAR daniel_candle_slot_2 = false
VAR daniel_candle_slot_3 = false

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
    - else:
        # speaker: Karol
        Masz wszystkie piec? Idealnie... Czas zaczac rytual kompilacji!
    }
}

-> END

