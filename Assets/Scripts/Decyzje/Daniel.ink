VAR czy_zna_plan = false
VAR liczba_swiec = 0
->korytarz_spotkanie
=== korytarz_spotkanie ===
// Sprawdzamy, czy gracz już raz rozmawiał z chłopakami
{ czy_zna_plan:
    -> dialog_loop
- else:
    -> pierwszy_dialog
}

=== pierwszy_dialog ===
# speaker: narrator
Na szkolnym korytarzu wpadasz na Karola i Daniela. Obaj wyglądają, jakby nie spali od co najmniej trzech patchy systemowych.

# speaker: Daniel
Stary, jesteś pewien? To zakazana wiedza... Nikt tego nie robił od czasów sesji w 2012!

# speaker: Karol
Nie mamy wyjścia! Albo to, albo warunek!

# speaker: Ty
O czym wy mówicie?

# speaker: Daniel
Jak to o czym? O projekcie z gier komputerowych na jutro! Jesteś gotowy?

# speaker: Ty
(zszokowany) Jaki projekt?!

# speaker: Karol
Nie panikuj. Mamy plan. Genialny plan. Ty pomożesz nam zebrać składniki, a my zajmiemy się… logistyką metafizyczną.

# speaker: Karol
Ogarnij nam świece porozrzucane po mapie. Konkretnie 5, wtedy wróć.
# enableDanielCandles

~ czy_zna_plan = true
-> END

=== dialog_loop ===
{ liczba_swiec < 5:
    # speaker: Daniel
    Znajdź wszystkie świece, potrzebujemy ich! Mamy ich obecnie {liczba_swiec}/5.
    # enableDanielCandles
- else:
    # speaker: Karol
    Masz wszystkie pięć? Idealnie... Czas zacząć rytuał kompilacji!
    // Tutaj możesz dodać przejście do kolejnej sceny
}
-> END
