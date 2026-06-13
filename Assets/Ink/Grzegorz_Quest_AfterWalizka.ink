VAR greeted_grzegorz_after_walizka = false

-> start

=== start ===
{ greeted_grzegorz_after_walizka == false:
    ~ greeted_grzegorz_after_walizka = true
    # speaker: Grzegorz
    Tak. To moja walizka.
    # speaker: Grzegorz
    Nie otwierales jej?
    # speaker: Grzegorz
    Dobrze. W srodku cos jeszcze oddycha.
    # speaker: Grzegorz
    Zardzewialy klucz brzeczal mi w kieszeni, teraz juz go nie czuje.
    # speaker: Grzegorz
    Lezy gdzies tutaj. Znajdz go, zanim on znajdzie ciebie.
    -> END
- else:
    # speaker: Grzegorz
    GDZIE JEST MOJ KLUCZ!!!!
    -> END
}
