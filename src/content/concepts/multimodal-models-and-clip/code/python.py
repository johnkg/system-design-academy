# Image patches and a CLIP-style matching loss, on fixed numbers so that the output is the same every run.
import math

SIDE, PATCH = 224, 16
patches = (SIDE // PATCH) ** 2
positions = patches + 1  # plus the learnable class token
print(f"{SIDE} x {SIDE} image with {PATCH} x {PATCH} patches: {patches} patches, {positions} positions")
print(f"attention scores per head per layer: {positions * positions}")

# Similarity of each image (row) with each caption (column); the right pairs are on the diagonal.
SIMILARITY = [[0.9, 0.2, 0.1], [0.1, 0.8, 0.3], [0.2, 0.1, 0.7]]
TEMPERATURE = 0.5


def softmax(values):
    exps = [math.exp(v / TEMPERATURE) for v in values]
    total = sum(exps)
    return [e / total for e in exps]


n = len(SIMILARITY)
by_image = [softmax(row) for row in SIMILARITY]  # which caption belongs to this image
by_caption = [softmax([SIMILARITY[i][j] for i in range(n)]) for j in range(n)]  # which image belongs to this caption
print("right caption for each image: " + ", ".join(f"{by_image[i][i]:.3f}" for i in range(n)))
image_loss = -sum(math.log(by_image[i][i]) for i in range(n)) / n
caption_loss = -sum(math.log(by_caption[j][j]) for j in range(n)) / n
print(f"loss: image to caption {image_loss:.3f}, caption to image {caption_loss:.3f}, average {(image_loss + caption_loss) / 2:.3f}")

# Zero-shot classification: the class whose text vector is closest to the image vector wins.
CLASSES = ["dog", "cat", "car"]
probs = softmax([0.8, 0.3, 0.1])
best = max(range(len(CLASSES)), key=lambda i: probs[i])
print("zero-shot: " + ", ".join(f"{c} {p:.3f}" for c, p in zip(CLASSES, probs)) + f" -> {CLASSES[best]}")
