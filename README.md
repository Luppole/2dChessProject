# 2D Chess

A chess game made in Unity by me and a friend, with artwork by another friend.

![The board after a checkmate on f7](docs/board.png)

## What it does

- Play against a friend on one computer, or against the computer on easy, medium or hard
- **Every rule of chess**: castling, en passant, promotion to any piece, checkmate, stalemate, repetition, the 50-move rule and draws without enough pieces
- Drag a piece, or click it and then click a square. The squares it can reach light up
- Chess clocks, from 1 minute to 15 minutes with 10 seconds added for every move
- The moves in algebraic notation, such as `Nf3` and `exd5`. Copy them as PGN and open them on any chess website
- Undo, captured pieces, the lead in points, and a mark on the last move
- Sounds for moves, captures, castling, check and the end of the game

## Run it

1. Install Unity 2021.3 through Unity Hub.
2. Open this folder as a project.
3. Open `Assets/Menu.unity` and press Play.

To make a program that runs without Unity, use File > Build Settings > Build.

## Play in a terminal

The rules don't need Unity, so the game also runs in a terminal. It only needs the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
cd Terminal
dotnet run -- hard
```

![A game in the terminal](docs/terminal.svg)

Use `two` instead of `hard` for two players. You can also start from any position, for example `dotnet run -- two "7k/P7/6K1/8/8/8/8/8 w - - 0 1"`.

## How it works

| Folder | What is in it |
| --- | --- |
| `Assets/Scripts/Rules` | The rules, the notation, the clock and the computer. Plain C#, without Unity |
| `Assets/Scripts` | The board, the pieces, the mouse and the panels in Unity |
| `Terminal` | The terminal version |
| `Tests` | Tests of the rules and the computer |

The computer looks a few moves ahead with alpha-beta search. It follows captures to the end, so it doesn't stop in the middle of an exchange. Easy looks one move ahead and sometimes overlooks something. Hard thinks for up to three seconds.

## Development

```bash
cd Tests
dotnet test
```

The tests count every possible game of a few moves from five difficult positions and compare the numbers with the [known results](https://www.chessprogramming.org/Perft_Results). One wrong rule would change them.

## License

MIT
