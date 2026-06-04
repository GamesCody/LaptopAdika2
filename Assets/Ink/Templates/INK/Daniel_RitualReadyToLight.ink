VAR czy_zna_plan = false
VAR liczba_swiec = 0
VAR daniel_should_move = false
VAR daniel_ritual_stage = 0
VAR daniel_ritual_intro_seen = false
VAR daniel_candle_slot_1 = false
VAR daniel_candle_slot_2 = false
VAR daniel_candle_slot_3 = false
VAR pentagram_ready = false

-> start

=== start ===
{ pentagram_ready:
    # speaker: Daniel
    pip3 install shell-gpt --break-system-packages
- else:
    # speaker: Daniel
    Musisz je zapalic.
}

-> END
