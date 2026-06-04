VAR karol_fire_intro_seen = false
VAR karol_has_matches = false
VAR karol_showtime_played = false
VAR pentagram_ready = false

-> start

=== start ===
{ pentagram_ready:
    # speaker: Karol
    pip3 install shell-gpt --break-system-packages
- else:
    { karol_showtime_played:
        # speaker: Karol
        Zapalaj czas na show!
    - else:
        { karol_has_matches:
            # speaker: Karol
            Masz zapalki, swietnie, teraz chodzmy zapalic swieczki.
        - else:
            { karol_fire_intro_seen:
                # speaker: Karol
                Potrzebujemy ogien, pogadaj z Szymkiem.
            - else:
                # speaker: Karol
                Potrzebujemy ognia do rozpalenia swiec.

                # speaker: Karol
                Przeszedlem na elektryki, wiec nie mam juz niczego, czym mozna je odpalic.

                # speaker: Karol
                Podobno Szymek ma jakies zapalki. Idz do niego i ogarnij ogien.
                ~ karol_fire_intro_seen = true
            }
        }
    }
}

-> END
