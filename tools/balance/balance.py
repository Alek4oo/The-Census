"""Draws the population (real and reported), the prices and the treasury from the CSV files of tools/headless.

Usage: python balance.py <output folder> <game.csv> [more games...]
Writes population.png, reported.png, prices.png and treasury.png.
With more than one file, every game is one thin line.
The labels are in Bulgarian, because the charts are for the thesis.

Example, from the root folder of the repository:
  dotnet run --project tools/headless -- 20 1 --csv tools/balance/out/game1.csv
  python tools/balance/balance.py tools/balance/out tools/balance/out/game1.csv
Needs: matplotlib (pip install matplotlib).
"""
import csv, os, sys
from datetime import datetime

import matplotlib
matplotlib.use("Agg")  # only files, no window
import matplotlib.pyplot as plt
from matplotlib.ticker import FuncFormatter

INK, MUTED, GRID = "#191919", "#666666", "#e4e4e4"
# Column in the CSV, name in the chart, colour. The colours can be told apart by colour-blind people too.
PRICES = [("food_price", "Храна", "#257de0"), ("wood_price", "Дърво", "#f47230"), ("stone_price", "Камък", "#00b894")]
BLUE = PRICES[0][2]
POPULATION = [("population", "Истинско", BLUE), ("reported_population", "Докладвано", PRICES[1][2])]


def read(path):
    """Returns the columns of one game: name -> list of values."""
    with open(path, newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    if not rows:
        sys.exit(f"{path} has no months in it.")
    game = {name: [float(row[name]) for row in rows] for name in rows[0] if name != "date"}
    game["date"] = [datetime.strptime(row["date"], "%Y-%m-%d") for row in rows]
    return game


def draw(games, series, title, unit, number_format, path):
    """One chart. series is a list of (column, name, colour); names are written at the end of the lines."""
    figure, axes = plt.subplots(figsize=(8, 4), dpi=200)
    many = len(games) > 1
    for column, name, colour in series:
        for game in games:
            axes.plot(game["date"], game[column], color=colour, linewidth=0.8 if many else 2, alpha=0.5 if many else 1)
        if len(series) > 1:
            end = sum(game[column][-1] for game in games) / len(games)
            axes.annotate(name, (games[0]["date"][-1], end), xytext=(8, 0), textcoords="offset points",
                          va="center", color=INK, fontsize=10)

    subtitle = f"{len(games)} игри с различен seed, без играч" if many else "Една игра, без играч"
    axes.set_title(title, loc="left", color=INK, fontsize=13, fontweight="bold", pad=24)
    axes.text(0, 1.04, f"{subtitle}. {unit}", transform=axes.transAxes, color=MUTED, fontsize=9)
    axes.yaxis.set_major_formatter(FuncFormatter(lambda value, _: number_format(value)))
    axes.grid(axis="y", color=GRID, linewidth=0.8)
    axes.set_axisbelow(True)
    axes.margins(x=0)
    axes.tick_params(colors=MUTED, length=0, labelsize=9)
    for side in ("top", "right", "left"):
        axes.spines[side].set_visible(False)
    axes.spines["bottom"].set_color(GRID)

    figure.tight_layout()
    figure.savefig(path)
    plt.close(figure)
    print("Wrote", path)


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    folder, games = sys.argv[1], [read(path) for path in sys.argv[2:]]
    os.makedirs(folder, exist_ok=True)

    def thousands(value):
        return f"{value:,.0f}".replace(",", " ")

    def gold(value):
        return f"{value:.2f}".replace(".", ",")

    draw(games, [("population", "Население", BLUE)], "Население на империята", "Брой хора",
         thousands, os.path.join(folder, "population.png"))
    draw(games, POPULATION, "Истинско и докладвано население", "Брой хора",
         thousands, os.path.join(folder, "reported.png"))
    draw(games, PRICES, "Цени на националния пазар", "Злато за единица стока",
         gold, os.path.join(folder, "prices.png"))
    draw(games, [("treasury", "Хазна", BLUE)], "Хазна", "Злато",
         thousands, os.path.join(folder, "treasury.png"))


if __name__ == "__main__":
    main()
