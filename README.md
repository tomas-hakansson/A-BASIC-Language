# A BASIC Language

[Download the ABL installer for Windows](https://abl.winsoft.se/abl.exe). Run the downloaded `abl.exe` and follow the installation instructions to install ABL.

The initial goal is to be able to run all games in the book [101 BASIC Computer Games](http://www.bitsavers.org/pdf/dec/_Books/101_BASIC_Computer_Games_Mar75.pdf) (1975). However, we do not support **bounce.bas** or **tower.bas**.

Of the 101 games, we support the ones followed by a 1:

| Game              | Supported |
|-------------------|:---------:|
| 23matches         |     1     |
| 3dplot            |     1     |
| aceyducey         |     1     |
| amazing           |     1     |
| animal            |     1     |
| awari             |     1     |
| bagels            |     1     |
| banner            |     1     |
| basketball        |     1     |
| batnum            |     1     |
| battle            |     1     |
| blackjack         |     1     |
| bombardment       |     1     |
| bombsaway         |     1     |
| ~~bounce~~        |   ~~0~~   |
| bowling           |     1     |
| boxing            |     1     |
| bug               |     1     |
| bullfight         |     1     |
| bullseye          |     1     |
| bunny             |     1     |
| buzzword          |     1     |
| calendar          |     1     |
| change            |     1     |
| checkers          |     1     |
| chemist           |     1     |
| chief             |     1     |
| chomp             |     1     |
| civilwar          |     0     |
| combat            |     1     |
| craps             |     1     |
| cube              |     0     |
| depthcharge       |     0     |
| diamond           |     0     |
| dice              |     1     |
| digits            |     0     |
| evenwins          |     1     |
| flipflop          |     0     |
| football          |     0     |
| ftball            |     0     |
| furtrader         |     0     |
| gameofevenwins    |     1     |
| golf              |     0     |
| gomoko            |     0     |
| guess             |     1     |
| gunner            |     0     |
| hammurabi         |     0     |
| hangman           |     0     |
| hello             |     1     |
| hexapawn          |     0     |
| hi-lo             |     1     |
| highiq            |     1     |
| hockey            |     1     |
| horserace         |     1     |
| hurkle            |     1     |
| kinema            |     1     |
| king              |     1     |
| lem               |     1     |
| letter            |     1     |
| life              |     0?    |
| lifefortwo        |     0?    |
| litquiz           |     1     |
| love              |     0     |
| lunar             |     1     |
| mastermind        |     0     |
| mathdice          |     1     |
| mugwump           |     1     |
| name              |     0     |
| nicomachus        |     1     |
| nim               |     0     |
| number            |     1     |
| onecheck          |     1     |
| orbit             |     1     |
| pizza             |     0     |
| poetry            |     1     |
| poker             |     0     |
| qubic             |     0?    |
| queen             |     1?    |
| reverse           |     1     |
| rocket            |     1     |
| rockscissors      |     1     |
| roulette          |     1     |
| russianroulette   |     1     |
| salvo             |     1     |
| sinewave          |     1     |
| slalom            |     1     |
| slots             |     1     |
| splat             |     1     |
| stars             |     1     |
| stockmarket       |     1     |
| superstartrek     |     0     |
| superstartrekins  |     0     |
| synonym           |     0     |
| target            |     0     |
| tictactoe1        |     1     |
| tictactoe2        |     1     |
| ~~tower~~         |   ~~0~~   |
| train             |     1     |
| trap              |     1     |
| war               |     1     |
| weekday           |     1     |
| word              |     1?    |

## Building and tests

Open `A-BASIC-Language/A-BASIC-Language.slnx` in Visual Studio and restore NuGet packages. The solution contains the Windows Forms application and `ABL.Tests`, a separate .NET Framework 4.8 MSTest project referencing the application executable. Run the tests through Test Explorer in either Debug or Release.

Test dependencies are written to `ABL.Tests/bin/<configuration>`, not the application's output directory. The application uses only framework assemblies; its output contains the executable, configuration file, debugging symbols, and the `Games` folder. After updating an existing checkout, rebuild the solution to remove previously copied test dependencies.

## Documentation

Documentation is located here: [https://abl.winsoft.se/](https://abl.winsoft.se/)

## Version history

### Version 1.0

- Emulates all games listed in the book 101 BASIC Computer Games (1975)

## Install ABL

[Download the Windows installer (abl.exe)](https://abl.winsoft.se/abl.exe), run it, and follow the installation instructions. ABL requires Windows and .NET Framework 4.8.
