; NOT RETAIL (150 line). The item shop's search box gets the keyboard, and gives it back.
; Our own code, for the free bytes after the 1.0.0.150 game's code (0xA1A0BC..0xA1B000).
; nasm -f bin shop-keyboard.asm -o shop-keyboard.bin
bits 32
org 0xA1A100

%define GETCHAR    0x7DA840          ; cdecl (key, wide vector*)
%define FREE       0x75BF1E          ; cdecl (memory)
%define INVOKE     0x472E50          ; edi = movie (name, text)
%define KEYDOWN    0x8D42D0
%define KEYUP      0x8D43A0
%define TICK       0x8991F0
%define DESTROY    0x4A2080
%define CLOSE      0x896C60
%define FLASH      0xE71D2C          ; Flash manager; +1C = the movie that has the keyboard
%define INPUT      0x2F2B144         ; +64 = the bindings; their mode at +1D8 (1 game, 2 text entry)
%define CONSOLE    0x2F1DE80         ; not 0 while the chat is being written
%define OPEN       0x2A8             ; the shop's open flag
; our data: the zero bytes after the game's data (0xAF4E634..0xAF4F000)
%define WANT       0xAF4E800
%define HELD       0xAF4E804
%define BEFORE     0xAF4E808         ; the movie that had the keyboard
%define TELL       0xAF4E80C
%define TEXT       0xAF4E810

entry_press:   jmp near press
entry_tick:    jmp near tick
entry_down:    jmp near down
entry_up:      jmp near up
entry_destroy: jmp near destroy
entry_close:   jmp near close

; the movie's command: "1" asks for the keyboard, "0" gives it back, anything else only asks for the state
press:
    mov eax, [esp+8]
    test eax, eax
    jz .told
    mov al, [eax]
    cmp al, '1'
    je .set
    cmp al, '0'
    jne .told
.set:
    and eax, 1
    mov [WANT], eax
.told:
    mov dword [TELL], 1
    mov eax, 1
    ret 8

; every frame of the shop, open or not
tick:
    pushad
    mov esi, ecx
    cmp dword [HELD], 0
    jne .held
    cmp dword [WANT], 0
    je .state
    mov dword [TELL], 1
    call take
    jmp .state
.held:
    call mustrelease
    jz .state
    call release
    mov dword [TELL], 1
.state:
    cmp dword [TELL], 0
    je .done
    mov dword [TELL], 0
    mov eax, [HELD]
    add eax, '0'
    mov [TEXT], eax
    mov eax, n_state
    call tell
.done:
    popad
    jmp TICK

; not zero when the keyboard has to go back
mustrelease:
    cmp dword [WANT], 0
    je .yes
    cmp byte [esi+OPEN], 0
    je .yes
    cmp dword [CONSOLE], 0
    jne .yes
    mov eax, [FLASH]
    cmp [eax+0x1C], esi
    jne .yes
    mov eax, [INPUT]
    cmp dword [eax+0x64+0x1D8], 2
    ret
.yes:
    or eax, 1
    ret

take:
    mov dword [WANT], 0
    cmp byte [esi+OPEN], 0
    je .no
    cmp dword [CONSOLE], 0
    jne .no
    mov ebx, [FLASH]
    test ebx, ebx
    jz .no
    mov edx, [INPUT]
    test edx, edx
    jz .no
    cmp dword [edx+0x64+0x1D8], 1
    jne .no
    mov eax, [ebx+0x1C]
    cmp eax, esi
    je .no
    mov [BEFORE], eax
    mov [ebx+0x1C], esi
    push 2
    call setmode
    mov dword [WANT], 1
    mov dword [HELD], 1
.no:
    ret

release:
    mov dword [WANT], 0
    mov dword [HELD], 0
    mov eax, [FLASH]
    test eax, eax
    jz .mode
    cmp [eax+0x1C], esi
    jne .mode
    mov edx, [BEFORE]
    mov [eax+0x1C], edx
.mode:
    cmp dword [CONSOLE], 0
    jne .end
    mov edx, [INPUT]
    test edx, edx
    jz .end
    cmp dword [edx+0x64+0x1D8], 2
    jne .end
    push 1
    call setmode
.end:
    ret

setmode:                             ; (mode)
    mov ecx, [INPUT]
    mov eax, [ecx]
    call [eax+4]
    mov ecx, eax
    mov edx, [eax]
    push dword [esp+4]
    call [edx+0x2C]
    ret 4

tell:                                ; eax = the movie's function, TEXT its text, esi = the shop
    push edi
    mov edi, [esi+8]
    test edi, edi
    jz .end
    push TEXT
    push eax
    call INVOKE
.end:
    pop edi
    ret

; a key goes down: its characters go to the movie, one call each, as decimal codes
; The game fills its 16-bit characters with ToAsciiEx, which writes bytes: for one character only the low byte is written, the high one is
; whatever the stack held. For two (a dead key the letter does not take) both are in the first one and the second is never written.
; Only ASCII goes on: the other bytes depend on the player's code page, and the item names of the client are English.
down:
    cmp dword [HELD], 0
    je .stock
    mov eax, [FLASH]
    cmp [eax+0x1C], ecx
    jne .stock
    push ebx
    push esi
    push edi
    push ebp
    mov esi, ecx
    mov eax, [esp+20]
    push 0
    push 0
    push 0
    push 0
    mov ecx, esp
    push ecx
    push dword [eax+0x48]
    call GETCHAR
    add esp, 8
    mov edi, [esp+4]
    mov ebp, [esp+8]
    sub ebp, edi
    shr ebp, 1                       ; how many characters
    jz .free
    cmp ebp, 2
    jbe .next
    mov ebp, 2
.next:
    movzx eax, byte [edi]
    inc edi
    lea ecx, [eax-1]
    cmp ecx, 127
    jae .skip
    call decimal
    mov eax, n_key
    call tell
.skip:
    dec ebp
    jnz .next
.free:
    mov eax, [esp+4]
    test eax, eax
    jz .end
    push eax
    call FREE
    add esp, 4
.end:
    add esp, 16
    pop ebp
    pop edi
    pop esi
    pop ebx
    mov al, 1
    ret 4
.stock:
    jmp KEYDOWN

decimal:                             ; eax -> TEXT
    push edi
    mov ebx, 10
    xor ecx, ecx
.digit:
    xor edx, edx
    div ebx
    add edx, '0'
    push edx
    inc ecx
    test eax, eax
    jnz .digit
    mov edi, TEXT
.write:
    pop edx
    mov [edi], dl
    inc edi
    loop .write
    mov byte [edi], 0
    pop edi
    ret

up:
    cmp dword [HELD], 0
    je .stock
    mov eax, [FLASH]
    cmp [eax+0x1C], ecx
    jne .stock
    mov al, 1
    ret 4
.stock:
    jmp KEYUP

destroy:
    cmp dword [HELD], 0
    je .stock
    pushad
    mov esi, ecx
    call release
    popad
.stock:
    mov dword [WANT], 0
    mov dword [TELL], 0
    jmp DESTROY

; the shop closes: the keyboard goes back at once, before what the game does next (at the end of a game it takes the shortcuts off itself)
close:
    cmp dword [HELD], 0
    je .stock
    pushad
    mov esi, ecx
    call release
    popad
    mov dword [TELL], 1
.stock:
    jmp CLOSE

n_state: db "amberSearchState", 0
n_key:   db "amberSearchKey", 0
