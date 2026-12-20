#!/bin/bash
set -e
icon() {
 echo "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 64 64'><path fill='white' fill-rule='evenodd' d='$2'/></svg>" | inkscape --pipe --export-width=192 --export-filename="Assets/Resources/Hud/$1.png" 2>/dev/null
}
icon Mark 'M2 7H62L53 20H21L28 30L20 42Z M26 50L44 25H59L34 61Z'
icon Boost 'M2 15H17L31 32L17 49H2L16 32Z M26 15H41L55 32L41 49H26L40 32Z'
icon Heal 'M23 7H41V23H57V41H41V57H23V41H7V23H23Z'
icon Guard 'M32 2L58 12V30Q57 49 32 62Q7 49 6 30V12Z M32 10L13 17V30Q14 44 32 54Q50 44 51 30V17Z M32 17L45 22V31Q44 40 32 47Z'
icon Core 'M32 1L59 17V47L32 63L5 47V17Z M32 9L12 21V43L32 55L52 43V21Z M32 15L44 32L32 49L20 32Z'
icon Tick 'M6 34L14 26L26 38L51 13L59 21L26 54Z'
icon Pip 'M12 9H60L50 55H2Z'
