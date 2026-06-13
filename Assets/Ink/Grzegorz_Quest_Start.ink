VAR greeted_grzegorz_quest = false

-> start

=== start ===
{ greeted_grzegorz_quest == false:
    ~ greeted_grzegorz_quest = true
    # speaker: Grzegorz
    Hej...
    # speaker: Grzegorz
    Nic sie nie stalo.
    # speaker: Grzegorz
    To tylko usmiech.
    # speaker: Grzegorz
    To tylko czerwone plamy na dloniach.
    # speaker: Grzegorz
    Nie pytaj, skad sie wziely.
    # speaker: Grzegorz
    Im dluzej patrzysz, tym bardziej boli mnie twarz.
    # speaker: Grzegorz
    A mnie bardzo nie podoba sie, kiedy ktos patrzy za dlugo.
    # speaker: Grzegorz
    Sluchaj uwaznie.
    # speaker: Grzegorz
    Kogos gonilem po tym pietrze.
    # speaker: Grzegorz
    Biegl szybko. Za szybko. A ja machalem rekami tak mocno, ze pogubilem kilka rzeczy.
    # speaker: Grzegorz
    Nie pytaj, dlaczego moje rece sa czerwone.
    # speaker: Grzegorz
    Moja walizka musiala wypasc gdzies na tym pietrze.
    # speaker: Grzegorz
    Przynies mi ja. Nie otwieraj jej. Nigdy jej nie otwieraj.
    -> END
- else:
    # speaker: Grzegorz
    GDZIE JEST MOJA WALIZKA!!!!
    -> END
}
