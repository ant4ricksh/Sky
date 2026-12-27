/* Multiply A (m x n) by B (n x p). Enter m n p, then A and B in row order. */
#include <stdio.h>
#define MAX 50
static double a[MAX][MAX], b[MAX][MAX];
static int read_matrix(double x[][MAX], int rows, int cols) {
    for (int i = 0; i < rows; ++i)
        for (int j = 0; j < cols; ++j)
            if (scanf("%lf", &x[i][j]) != 1) return 0;
    return 1;
}
int main(void) {
    int m, n, p;
    puts("Enter m n p (1 to 50):");
    if (scanf("%d%d%d", &m, &n, &p) != 3 || m < 1 || n < 1 || p < 1 ||
        m > MAX || n > MAX || p > MAX) return 1;
    puts("Enter A, then B, row by row:");
    if (!read_matrix(a,m,n) || !read_matrix(b,n,p)) return 1;
    puts("Product:");
    for (int i = 0; i < m; ++i) {
        for (int j = 0; j < p; ++j) {
            double sum = 0;
            for (int k = 0; k < n; ++k) sum += a[i][k] * b[k][j];
            printf("%g%c", sum, j == p-1 ? '\n' : ' ');
        }
    }
    return 0;
}
