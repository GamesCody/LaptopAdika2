VAR greeted_grzegorz_after_mask = false

-> start

=== start ===
{ greeted_grzegorz_after_mask == false:
    ~ greeted_grzegorz_after_mask = true
    # speaker: Grzegorz
    Oddaj maske.
    # speaker: Grzegorz
    Widzisz ten usmiech? Bez niej wyglada jeszcze gorzej.
    # speaker: Grzegorz
    Paczka majeranku dla zatrzymania bolu gdzies mi wypadla.
    # speaker: Grzegorz
    Potrzebuje jej, zeby zatrzymac bol, zanim znowu zaczne slyszec jego kroki pod skora.
    # speaker: Grzegorz
    Przynies ja. Szybko.
    -> END
- else:
    # speaker: Grzegorz
    GDZIE JEST MOJ MAJERANEK!!!!
    -> END
}
