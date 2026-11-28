public class Solution 
{
    public int JobScheduling(int[] startTime, int[] endTime, int[] profit)
    {
        int size = startTime.Length;

        // Create a list of jobs from the input arrays
        Job[] jobs = new Job[size];
        for (int i = 0; i < size; ++i)
        {
            jobs[i] = new Job(startTime[i], endTime[i], profit[i]);
        }

        // Create two arrays, one for storing the maximum profit that can be obtained by choosing job i
        // The other for storing the maximum value till a specific index
        int[] jobProfitMax = new int[size];
        int[] maxProfit = new int[size];

        Array.Sort(jobs, (a, b) => a.End.CompareTo(b.End));

        // Iterate all the jobs ascending by their end date
        for (int i = 0; i < size; ++i)
        {
            Job curentJob = jobs[i];

            // Check the index of the last job which can be started before starting current job
            int index = FindLastCompatibleJobIndex(i);

            // Now what we do is we add the current profit with the max profit value stored between [0..index]
            jobProfitMax[i] = curentJob.Profit + (index < 0 ? 0 : maxProfit[index]);

            // We also update the profit encountered till now, if thats the case
            maxProfit[i] = Math.Max(jobProfitMax[i], i - 1 >= 0 ? maxProfit[i - 1] : jobProfitMax[i]);
        }

        return maxProfit[size - 1];

        int FindLastCompatibleJobIndex(int currentIndex)
        {
            int left = 0, right = currentIndex - 1;

            while (left <= right)
            {
                int m = (left + right) >> 1;

                if (jobs[m].End <= jobs[currentIndex].Start && jobs[currentIndex].Start < jobs[m + 1].End)
                {
                    return m;
                }

                if (jobs[m].End > jobs[currentIndex].Start)
                {
                    right = m - 1;
                    continue;
                }

                left = m + 1;
            }

            return -1;
        }
    }

    public record struct Job(int Start, int End, int Profit);
}